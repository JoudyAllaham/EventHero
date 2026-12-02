using EventHero.Application.Common;
using EventHero.Application.Incidents;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Incidents;

public class IncidentImageService : IIncidentImageService
{
    private readonly EventHeroDbContext _db;
    private readonly UploadSettings _settings;

    public IncidentImageService(EventHeroDbContext db, UploadSettings settings)
    {
        _db = db;
        _settings = settings;
    }

    public async Task<ServiceResult<IncidentImageDto>> UploadAsync(Caller caller, int incidentId, string fileName, long size, Stream content, bool isLivePhoto = false)
    {
        var incident = await _db.Incidents.FindAsync(incidentId);
        if (incident == null) return ServiceResult<IncidentImageDto>.NotFound("Incident not found.");

        // Who uploads decides the photo type:
        // the visitor who sent the report -> Before, a field team member -> After
        ImageType type;
        if (caller.IsFieldTeam)
        {
            if (incident.Status is not (IncidentStatus.Assigned or IncidentStatus.InProgress or IncidentStatus.Resolved))
                return ServiceResult<IncidentImageDto>.Fail("The field team can add a photo only after the report is assigned.");
            // Day 11: only the team that got this report can add its "after" photo
            var onThisReport = await _db.Assignments.AnyAsync(a => a.IncidentId == incidentId && a.Status != AssignmentStatus.Cancelled
                                                                && _db.TeamMembers.Any(m => m.TeamId == a.TeamId && m.UserId == caller.UserId));
            if (!onThisReport)
                return ServiceResult<IncidentImageDto>.Forbidden("Only the team working on this report can add its photo.");
            type = ImageType.After;
        }
        else if (incident.ReporterId == caller.UserId)
        {
            if (incident.Status is IncidentStatus.Resolved or IncidentStatus.Closed or IncidentStatus.Rejected)
                return ServiceResult<IncidentImageDto>.Fail($"This report is {incident.Status}, so photos can't be added.");
            type = ImageType.Before;
        }
        else
        {
            return ServiceResult<IncidentImageDto>.Forbidden("You can add photos only to your own reports.");
        }

        // Rule 1: size
        if (size == 0) return ServiceResult<IncidentImageDto>.Fail("The file is empty.");
        if (size > ImageRules.MaxBytes) return ServiceResult<IncidentImageDto>.Fail("The photo is too big. The limit is 5 MB.");

        // Rule 2: the name must end with .jpg / .jpeg / .png
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!ImageRules.AllowedExtensions.Contains(ext))
            return ServiceResult<IncidentImageDto>.Fail("Only JPG and PNG photos are allowed.");

        // Rule 3: the first bytes must really be a JPG or PNG (a renamed .exe is refused)
        var header = new byte[8];
        var read = await content.ReadAsync(header);
        var realExt = DetectImage(header, read);
        if (realExt == null)
            return ServiceResult<IncidentImageDto>.Fail("This file is not a real JPG or PNG photo.");
        content.Position = 0;

        // Rule 4: not too many photos on one report
        if (await _db.IncidentImages.CountAsync(i => i.IncidentId == incidentId) >= ImageRules.MaxImagesPerIncident)
            return ServiceResult<IncidentImageDto>.Fail($"A report can have at most {ImageRules.MaxImagesPerIncident} photos.");

        // Save the file with a new random name (never the visitor's file name)
        var relativePath = Path.Combine("incidents", incidentId.ToString(), $"{Guid.NewGuid():N}{realExt}");
        var fullPath = Path.Combine(_settings.RootFolder, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using (var file = File.Create(fullPath))
            await content.CopyToAsync(file);

        var image = new IncidentImage
        {
            IncidentId = incidentId,
            FilePath = relativePath.Replace('\\', '/'),
            ImageType = type,
            UploadedById = caller.UserId,
            IsLivePhoto = isLivePhoto && type == ImageType.Before, // only the visitor's photo counts for trust
            UploadedAt = DateTime.UtcNow
        };
        _db.IncidentImages.Add(image);
        await _db.SaveChangesAsync();

        return ServiceResult<IncidentImageDto>.Ok(ToDto(image));
    }

    public async Task<ServiceResult<IList<IncidentImageDto>>> GetAllAsync(Caller caller, int incidentId)
    {
        var error = await CheckCanViewAsync(caller, incidentId);
        if (error != null) return Fail<IList<IncidentImageDto>>(error.Value);

        var images = await _db.IncidentImages.Where(i => i.IncidentId == incidentId)
                                             .OrderBy(i => i.UploadedAt).ToListAsync();
        return ServiceResult<IList<IncidentImageDto>>.Ok(images.Select(ToDto).ToList());
    }

    public async Task<ServiceResult<ImageFile>> GetFileAsync(Caller caller, int incidentId, int imageId)
    {
        var error = await CheckCanViewAsync(caller, incidentId);
        if (error != null) return Fail<ImageFile>(error.Value);

        var image = await _db.IncidentImages.FirstOrDefaultAsync(i => i.ImageId == imageId && i.IncidentId == incidentId);
        if (image == null) return ServiceResult<ImageFile>.NotFound("Photo not found.");

        var fullPath = Path.Combine(_settings.RootFolder, image.FilePath);
        if (!File.Exists(fullPath)) return ServiceResult<ImageFile>.NotFound("Photo file is missing.");

        var contentType = fullPath.EndsWith(".png") ? "image/png" : "image/jpeg";
        return ServiceResult<ImageFile>.Ok(new ImageFile(fullPath, contentType));
    }

    // ---------- helpers ----------

    // Who may see the photos: the reporter, the event's Admin, the Super Admin, the field team.
    private async Task<(ServiceError Type, string Message)?> CheckCanViewAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return (ServiceError.NotFound, "Incident not found.");

        var allowed = caller.IsSuperAdmin
                   || incident.ReporterId == caller.UserId
                   || (caller.IsAdmin && incident.Event!.AdminUserId == caller.UserId)
                   || (caller.IsFieldTeam && await TeamCanViewAsync(caller.UserId, incident));
        return allowed ? null : (ServiceError.Forbidden, "You can't view the photos of this report.");
    }

    // Day 18 fix: a team member sees the photos of their own tasks only.
    // A lost child is different: every team of the SAME event must see the photo.
    private async Task<bool> TeamCanViewAsync(int userId, Incident incident)
    {
        var hasTask = await _db.Assignments.AnyAsync(a => a.IncidentId == incident.IncidentId && a.Status != AssignmentStatus.Cancelled
                                                       && _db.TeamMembers.Any(m => m.TeamId == a.TeamId && m.UserId == userId));
        if (hasTask) return true;

        return await _db.LostChildren.AnyAsync(c => c.IncidentId == incident.IncidentId)
            && await _db.TeamMembers.AnyAsync(m => m.UserId == userId && m.Team!.EventId == incident.EventId && m.Team.IsActive);
    }

    private static ServiceResult<T> Fail<T>((ServiceError Type, string Message) error) =>
        error.Type == ServiceError.NotFound
            ? ServiceResult<T>.NotFound(error.Message)
            : ServiceResult<T>.Forbidden(error.Message);

    // JPG files start with FF D8 FF. PNG files start with 89 50 4E 47 0D 0A 1A 0A.
    private static string? DetectImage(byte[] h, int length)
    {
        if (length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
        if (length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
                        && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A) return ".png";
        return null;
    }

    private static IncidentImageDto ToDto(IncidentImage i) => new()
    {
        ImageId = i.ImageId,
        IncidentId = i.IncidentId,
        ImageType = i.ImageType,
        IsLivePhoto = i.IsLivePhoto,
        Url = $"/api/incidents/{i.IncidentId}/images/{i.ImageId}/file",
        UploadedAt = i.UploadedAt
    };
}

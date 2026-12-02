using EventHero.Application.Common;
using EventHero.Application.Incidents;
using EventHero.Application.LostChildren;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.LostChildren;

public class LostChildService : ILostChildService
{
    private readonly EventHeroDbContext _db;
    private readonly IIncidentService _incidents;
    private readonly IIncidentImageService _images;

    public LostChildService(EventHeroDbContext db, IIncidentService incidents, IIncidentImageService images)
    {
        _db = db;
        _incidents = incidents;
        _images = images;
    }

    public async Task<ServiceResult<LostChildDto>> CreateAsync(int parentId, CreateLostChildRequest r, LostChildPhoto? photo)
    {
        var categoryId = await _db.Categories.Where(c => c.CategoryName == "Lost Person").Select(c => (int?)c.CategoryId).FirstOrDefaultAsync();
        if (categoryId == null) return ServiceResult<LostChildDto>.Fail("The 'Lost Person' category is missing.");

        // 1) A normal report, so ALL the usual rules apply (during the event, inside the area, valid zone).
        //    The "Lost Person" category makes it Critical automatically.
        var created = await _incidents.CreateAsync(parentId, new CreateIncidentRequest
        {
            EventId = r.EventId,
            Title = $"Lost child: {r.ChildName.Trim()}",
            Description = $"{r.ChildName.Trim()}, {r.Age} years old. Wearing: {r.Clothes.Trim()}."
                        + (string.IsNullOrWhiteSpace(r.MoreDetails) ? "" : " " + r.MoreDetails.Trim()),
            CategoryId = categoryId.Value,
            ZoneId = r.LastSeenZoneId,
            Latitude = r.Latitude,
            Longitude = r.Longitude,
            ContactPhone = r.ContactPhone
        });
        if (!created.Succeeded) return ServiceResult<LostChildDto>.Fail(created.Error!);
        var incidentId = created.Value!.IncidentId;

        // 2) The photo (the same safe upload as Day 6: JPG/PNG only, 5 MB). If it fails, the report still counts.
        int? photoId = null;
        string? photoWarning = null;
        if (photo != null && photo.Size > 0)
        {
            var uploaded = await _images.UploadAsync(new Caller(parentId, false, false), incidentId, photo.FileName, photo.Size, photo.Content);
            if (uploaded.Succeeded) photoId = uploaded.Value!.ImageId;
            else photoWarning = "The report was sent, but the photo was not saved: " + uploaded.Error;
        }

        // 3) The child's details
        _db.LostChildren.Add(new LostChild
        {
            IncidentId = incidentId,
            ChildName = r.ChildName.Trim(),
            Age = r.Age!.Value,
            Clothes = r.Clothes.Trim(),
            LastSeenZoneId = r.LastSeenZoneId,
            PhotoImageId = photoId
        });
        await _db.SaveChangesAsync();

        var dto = (await GetDtoAsync(incidentId))!;
        dto.PhotoWarning = photoWarning;
        return ServiceResult<LostChildDto>.Ok(dto);
    }

    public async Task<ServiceResult<LostChildDto>> MarkFoundAsync(Caller caller, int incidentId)
    {
        var child = await _db.LostChildren.Include(c => c.Incident!).ThenInclude(i => i.Event)
                                          .FirstOrDefaultAsync(c => c.IncidentId == incidentId);
        if (child == null) return ServiceResult<LostChildDto>.NotFound("Lost child report not found.");
        if (!await IsStaffAsync(caller, child.Incident!.Event!)) return ServiceResult<LostChildDto>.Forbidden("Only the staff of this event can do this.");
        if (child.IsFound) return ServiceResult<LostChildDto>.Fail("This child was already found.");

        var now = DateTime.UtcNow;
        child.IsFound = true;
        child.FoundAt = now;
        child.FoundById = caller.UserId;

        // The report is solved
        var incident = child.Incident;
        var oldStatus = incident.Status;
        incident.Status = IncidentStatus.Resolved;
        incident.ResolvedAt = now;
        incident.UpdatedAt = now;

        // Any team still working on it is done, and free again
        var open = await _db.Assignments.Include(a => a.Team)
            .Where(a => a.IncidentId == incidentId && a.Status != AssignmentStatus.Resolved && a.Status != AssignmentStatus.Cancelled)
            .ToListAsync();
        foreach (var a in open)
        {
            a.Status = AssignmentStatus.Resolved;
            a.CompletedAt = now;
            a.UpdatedAt = now;
            if (a.Team!.Status == TeamStatus.Busy) a.Team.Status = TeamStatus.Available;
        }

        _db.ReportUpdates.Add(new ReportUpdate
        {
            IncidentId = incidentId,
            UserId = caller.UserId,
            OldStatus = oldStatus.ToString(),
            NewStatus = IncidentStatus.Resolved.ToString(),
            Note = $"Child found: {child.ChildName}",
            CreatedAt = now
        });
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = caller.UserId,
            Action = "LostChildFound",
            EntityName = "Incident",
            EntityId = incidentId,
            Details = child.ChildName,
            CreatedAt = now
        });
        await _db.SaveChangesAsync();

        return ServiceResult<LostChildDto>.Ok((await GetDtoAsync(incidentId))!);
    }

    public async Task<ServiceResult<IList<LostChildDto>>> GetForEventAsync(Caller caller, int eventId, bool includeFound)
    {
        var ev = await _db.Events.FindAsync(eventId);
        if (ev == null) return ServiceResult<IList<LostChildDto>>.NotFound("Event not found.");
        if (!await IsStaffAsync(caller, ev)) return ServiceResult<IList<LostChildDto>>.Forbidden("Only the staff of this event can see this.");

        var q = _db.LostChildren.Where(c => c.Incident!.EventId == eventId);
        if (!includeFound) q = q.Where(c => !c.IsFound);
        var list = await Project(q.OrderByDescending(c => c.Incident!.CreatedAt)).ToListAsync();
        return ServiceResult<IList<LostChildDto>>.Ok(list);
    }

    // ---------- helpers ----------

    // The event's Admin, the Super Admin, or a member of any active team of the event
    private async Task<bool> IsStaffAsync(Caller caller, Event ev) =>
        caller.IsSuperAdmin
        || (caller.IsAdmin && ev.AdminUserId == caller.UserId)
        || (caller.IsFieldTeam && await _db.TeamMembers.AnyAsync(m => m.UserId == caller.UserId && m.Team!.EventId == ev.EventId && m.Team.IsActive));

    private Task<LostChildDto?> GetDtoAsync(int incidentId) =>
        Project(_db.LostChildren.Where(c => c.IncidentId == incidentId)).FirstOrDefaultAsync();

    private static IQueryable<LostChildDto> Project(IQueryable<LostChild> q) =>
        q.Select(c => new LostChildDto
        {
            IncidentId = c.IncidentId,
            ReferenceNumber = c.Incident!.ReferenceNumber,
            ChildName = c.ChildName,
            Age = c.Age,
            Clothes = c.Clothes,
            LastSeenZoneName = c.LastSeenZone != null ? c.LastSeenZone.ZoneName : null,
            PhotoUrl = c.PhotoImageId != null ? "api/incidents/" + c.IncidentId + "/images/" + c.PhotoImageId + "/file" : null,
            IsFound = c.IsFound,
            FoundAt = c.FoundAt,
            CreatedAt = c.Incident.CreatedAt
        });
}

using EventHero.Application.Common;
using EventHero.Application.Incidents;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Incidents;

public class IncidentService : IIncidentService
{
    private readonly EventHeroDbContext _db;

    public IncidentService(EventHeroDbContext db) => _db = db;

    // ---------- Visitor ----------

    public async Task<ServiceResult<IncidentDto>> CreateAsync(int reporterId, CreateIncidentRequest request)
    {
        var ev = await _db.Events.FindAsync(request.EventId);
        if (ev == null || !ev.IsActive)
            return ServiceResult<IncidentDto>.NotFound("Event not found.");

        // Rule: reports only while the event is running
        var now = DateTime.UtcNow;
        if (now < ev.StartsAt || now > ev.EndsAt)
            return ServiceResult<IncidentDto>.Fail("This event is not running now. Reports are allowed only during the event.");

        var error = await CheckDetailsAsync(ev, request.CategoryId, request.ZoneId, request.Latitude!.Value, request.Longitude!.Value, request.IsSos);
        if (error != null) return ServiceResult<IncidentDto>.Fail(error);

        var incident = new Incident
        {
            ReferenceNumber = "TMP-" + Guid.NewGuid().ToString("N")[..16], // replaced below
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CategoryId = request.CategoryId,
            EventId = ev.EventId,
            ZoneId = request.ZoneId,
            Latitude = request.Latitude!.Value,
            Longitude = request.Longitude!.Value,
            LocationDetails = request.LocationDetails?.Trim(),
            ContactPhone = request.ContactPhone?.Trim(),
            Priority = request.IsSos ? IncidentPriority.Critical : await StartPriorityAsync(request.CategoryId),
            Status = IncidentStatus.New,
            ReporterId = reporterId,
            CreatedAt = now
        };

        // Save first to get the id, then build the reference number from it: EH-2026-00001
        await using var tx = await _db.Database.BeginTransactionAsync();
        _db.Incidents.Add(incident);
        await _db.SaveChangesAsync();
        incident.ReferenceNumber = $"EH-{now.Year}-{incident.IncidentId:D5}";
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return ServiceResult<IncidentDto>.Ok((await GetDtoAsync(incident.IncidentId))!);
    }

    public async Task<IList<IncidentDto>> GetMyAsync(int reporterId) =>
        await Project(_db.Incidents.Where(i => i.ReporterId == reporterId)
                                   .OrderByDescending(i => i.CreatedAt))
              .ToListAsync();

    public async Task<ServiceResult<IncidentDto>> UpdateAsync(int reporterId, int id, UpdateIncidentRequest request)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == id);
        if (incident == null) return ServiceResult<IncidentDto>.NotFound("Incident not found.");
        if (incident.ReporterId != reporterId) return ServiceResult<IncidentDto>.Forbidden("You can edit only your own reports.");
        if (incident.Status != IncidentStatus.New)
            return ServiceResult<IncidentDto>.Fail("This report is already being handled, so it can't be edited.");

        var error = await CheckDetailsAsync(incident.Event!, request.CategoryId, request.ZoneId, request.Latitude!.Value, request.Longitude!.Value);
        if (error != null) return ServiceResult<IncidentDto>.Fail(error);

        incident.Title = request.Title.Trim();
        incident.Description = request.Description.Trim();
        if (incident.CategoryId != request.CategoryId)
            incident.Priority = await StartPriorityAsync(request.CategoryId);
        incident.CategoryId = request.CategoryId;
        incident.ZoneId = request.ZoneId;
        incident.Latitude = request.Latitude!.Value;
        incident.Longitude = request.Longitude!.Value;
        incident.LocationDetails = request.LocationDetails?.Trim();
        incident.ContactPhone = request.ContactPhone?.Trim();
        incident.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return ServiceResult<IncidentDto>.Ok((await GetDtoAsync(id))!);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int reporterId, int id)
    {
        var incident = await _db.Incidents.FindAsync(id);
        if (incident == null) return ServiceResult<bool>.NotFound("Incident not found.");
        if (incident.ReporterId != reporterId) return ServiceResult<bool>.Forbidden("You can delete only your own reports.");
        if (incident.Status != IncidentStatus.New)
            return ServiceResult<bool>.Fail("Only a report that is still New can be deleted.");

        _db.Incidents.Remove(incident);
        await _db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }

    // ---------- Admin / everyone ----------

    // Search + filters + pages. Each filter is added only if the Admin filled it in.
    public async Task<PagedResult<IncidentDto>> SearchAsync(Caller caller, IncidentQuery q)
    {
        var query = VisibleTo(caller);

        if (q.EventId.HasValue) query = query.Where(i => i.EventId == q.EventId);
        if (q.CategoryId.HasValue) query = query.Where(i => i.CategoryId == q.CategoryId);
        if (q.ZoneId.HasValue) query = query.Where(i => i.ZoneId == q.ZoneId);
        if (q.Status.HasValue) query = query.Where(i => i.Status == q.Status);
        if (q.Priority.HasValue) query = query.Where(i => i.Priority == q.Priority);
        if (q.From.HasValue) query = query.Where(i => i.CreatedAt >= q.From);
        if (q.To.HasValue) query = query.Where(i => i.CreatedAt <= q.To);

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var word = q.Search.Trim();
            query = query.Where(i => i.Title.Contains(word)
                                  || i.Description.Contains(word)
                                  || i.ReferenceNumber.Contains(word)
                                  || (i.LocationDetails != null && i.LocationDetails.Contains(word)));
        }

        // Count all matches first, then bring only one page (newest first)
        var total = await query.CountAsync();
        var items = await Project(query.OrderByDescending(i => i.CreatedAt)
                                       .Skip((q.Page - 1) * q.PageSize)
                                       .Take(q.PageSize))
                          .ToListAsync();

        return new PagedResult<IncidentDto> { Items = items, Page = q.Page, PageSize = q.PageSize, TotalCount = total };
    }

    public async Task<ServiceResult<IncidentDto>> GetByIdAsync(Caller caller, int id)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == id);
        if (incident == null) return ServiceResult<IncidentDto>.NotFound("Incident not found.");

        // A visitor sees only their own report. An Admin sees only their event's reports.
        var allowed = caller.IsSuperAdmin
                   || incident.ReporterId == caller.UserId
                   || (caller.IsAdmin && incident.Event!.AdminUserId == caller.UserId);
        if (!allowed) return ServiceResult<IncidentDto>.Forbidden("You can't view this report.");

        return ServiceResult<IncidentDto>.Ok((await GetDtoAsync(id))!);
    }

    public async Task<ServiceResult<IncidentDto>> UpdateStatusAsync(Caller caller, int id, UpdateIncidentStatusRequest request)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == id);
        if (incident == null) return ServiceResult<IncidentDto>.NotFound("Incident not found.");
        if (!caller.IsSuperAdmin && incident.Event!.AdminUserId != caller.UserId)
            return ServiceResult<IncidentDto>.Forbidden("Only the Admin of this event can change the status.");

        var from = incident.Status;
        var to = request.Status!.Value;
        var error = CheckStatusChange(from, to);
        if (error != null) return ServiceResult<IncidentDto>.Fail(error);

        incident.Status = to;
        incident.UpdatedAt = DateTime.UtcNow;
        if (to == IncidentStatus.Resolved) incident.ResolvedAt = incident.UpdatedAt;

        // Day 19: every decision goes into the report's timeline, with the reason, so the visitor sees what happened
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (to == IncidentStatus.Rejected && request.IsFake)
        {
            note ??= "Checked: this report was not real.";
            await AddStrikeAsync(incident.ReporterId);
        }
        if (to == IncidentStatus.Rejected) await CancelOpenTasksAsync(incident.IncidentId);
        _db.ReportUpdates.Add(new ReportUpdate
        {
            IncidentId = incident.IncidentId,
            UserId = caller.UserId,
            OldStatus = from.ToString(),
            NewStatus = to.ToString(),
            Note = note,
            CreatedAt = incident.UpdatedAt.Value
        });
        await _db.SaveChangesAsync();

        return ServiceResult<IncidentDto>.Ok((await GetDtoAsync(id))!);
    }

    public async Task<ServiceResult<IncidentDto>> UpdatePriorityAsync(Caller caller, int id, UpdateIncidentPriorityRequest request)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == id);
        if (incident == null) return ServiceResult<IncidentDto>.NotFound("Incident not found.");
        if (!caller.IsSuperAdmin && incident.Event!.AdminUserId != caller.UserId)
            return ServiceResult<IncidentDto>.Forbidden("Only the Admin of this event can change the priority.");

        var priority = request.Priority!.Value;
        if (!Enum.IsDefined(priority)) return ServiceResult<IncidentDto>.Fail("Unknown priority.");
        if (incident.Status is IncidentStatus.Resolved or IncidentStatus.Closed or IncidentStatus.Rejected)
            return ServiceResult<IncidentDto>.Fail($"This report is {incident.Status}, so its priority can't change.");

        incident.Priority = priority;
        incident.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult<IncidentDto>.Ok((await GetDtoAsync(id))!);
    }

    // Day 19: a fake report = 1 strike for the sender. 3 strikes = the account is blocked (the strikes follow the
    // visitor to every event). The Super Admin can turn the account back on, which clears the strikes.
    public const int StrikesToBlock = 3;

    private async Task AddStrikeAsync(int userId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return;
        user.StrikeCount++;
        if (user.StrikeCount >= StrikesToBlock) user.IsActive = false;
    }

    // A rejected report: any group still sent to it (e.g. to check it) is called back and is free again
    private async Task CancelOpenTasksAsync(int incidentId)
    {
        var open = await _db.Assignments.Include(a => a.Team)
            .Where(a => a.IncidentId == incidentId && a.Status != AssignmentStatus.Resolved && a.Status != AssignmentStatus.Cancelled)
            .ToListAsync();
        foreach (var a in open)
        {
            a.Status = AssignmentStatus.Cancelled;
            a.UpdatedAt = DateTime.UtcNow;
            var otherOpen = await _db.Assignments.AnyAsync(x => x.TeamId == a.TeamId && x.AssignmentId != a.AssignmentId
                                                              && x.Status != AssignmentStatus.Resolved && x.Status != AssignmentStatus.Cancelled);
            if (!otherOpen && a.Team!.Status == TeamStatus.Busy) a.Team.Status = TeamStatus.Available;
        }
    }

    // ---------- rules ----------

    // Category, zone and location must be valid for this event.
    private async Task<string?> CheckDetailsAsync(Event ev, int categoryId, int? zoneId, double lat, double lng, bool isSos = false)
    {
        if (!await _db.Categories.AnyAsync(c => c.CategoryId == categoryId && c.IsActive))
            return "Category not found.";

        if (zoneId.HasValue && !await _db.Zones.AnyAsync(z => z.ZoneId == zoneId && z.EventId == ev.EventId && z.IsActive))
            return "This zone is not part of the event.";

        // Rule: the place must be inside the event area. An SOS is the exception: help goes to where the person really is.
        if (isSos) return null;
        var distance = Geo.DistanceMeters(ev.CenterLatitude, ev.CenterLongitude, lat, lng);
        if (distance > ev.RadiusMeters)
            return $"This location is outside the event area ({distance:0} m from the center, the limit is {ev.RadiusMeters} m).";

        return null;
    }

    // A first priority from the category. The AI will suggest a better one later (Day 9).
    private async Task<IncidentPriority> StartPriorityAsync(int categoryId)
    {
        var name = await _db.Categories.Where(c => c.CategoryId == categoryId).Select(c => c.CategoryName).FirstOrDefaultAsync();
        return name switch
        {
            "Lost Person" => IncidentPriority.Critical, // a lost child is always critical
            "Fire or Smoke" or "Medical" => IncidentPriority.High,
            _ => IncidentPriority.Medium
        };
    }

    // The status only moves forward. Rejected is allowed only before work starts.
    private static string? CheckStatusChange(IncidentStatus from, IncidentStatus to)
    {
        if (from == to) return $"The report is already {from}.";
        if (from is IncidentStatus.Closed or IncidentStatus.Rejected) return $"This report is {from}, so its status can't change.";
        if (to == IncidentStatus.New) return "A report can't go back to New.";
        if (to == IncidentStatus.Rejected)
            return from is IncidentStatus.New or IncidentStatus.Approved ? null : "A report can be rejected only before a team is assigned.";
        return to > from ? null : $"The status can't go back from {from} to {to}.";
    }

    // Admin: only their own events. Super Admin: everything.
    private IQueryable<Incident> VisibleTo(Caller caller) =>
        caller.IsSuperAdmin
            ? _db.Incidents
            : _db.Incidents.Where(i => i.Event!.AdminUserId == caller.UserId);

    private Task<IncidentDto?> GetDtoAsync(int id) =>
        Project(_db.Incidents.Where(i => i.IncidentId == id)).FirstOrDefaultAsync();

    // Turns the table rows into DTOs (one SQL query with the names joined in)
    private IQueryable<IncidentDto> Project(IQueryable<Incident> query) =>
        query.Select(i => new IncidentDto
        {
            IncidentId = i.IncidentId,
            ReferenceNumber = i.ReferenceNumber,
            Title = i.Title,
            Description = i.Description,
            CategoryId = i.CategoryId,
            CategoryName = i.Category!.CategoryName,
            EventId = i.EventId,
            EventName = i.Event!.EventName,
            ZoneId = i.ZoneId,
            ZoneName = i.Zone != null ? i.Zone.ZoneName : null,
            Latitude = i.Latitude,
            Longitude = i.Longitude,
            LocationDetails = i.LocationDetails,
            ContactPhone = i.ContactPhone,
            Priority = i.Priority,
            Status = i.Status,
            ReporterId = i.ReporterId,
            ReporterName = _db.Users.Where(u => u.Id == i.ReporterId).Select(u => u.FullName).FirstOrDefault(),
            CreatedAt = i.CreatedAt,
            UpdatedAt = i.UpdatedAt,
            ResolvedAt = i.ResolvedAt
        });
}

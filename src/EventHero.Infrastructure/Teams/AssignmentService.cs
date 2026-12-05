using EventHero.Application.Assignments;
using EventHero.Application.Common;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Teams;

public class AssignmentService : IAssignmentService
{
    private readonly EventHeroDbContext _db;

    public AssignmentService(EventHeroDbContext db) => _db = db;

    public async Task<IList<AssignmentDto>> GetMyAsync(int userId, bool includeFinished)
    {
        // The teams I belong to
        var myTeams = _db.TeamMembers.Where(m => m.UserId == userId).Select(m => m.TeamId);

        var query = _db.Assignments.Where(a => myTeams.Contains(a.TeamId));
        if (!includeFinished)
            query = query.Where(a => a.Status != AssignmentStatus.Resolved && a.Status != AssignmentStatus.Cancelled);

        return await Project(query.OrderByDescending(a => a.AssignedAt)).ToListAsync();
    }

    // ---------- Part 1: nearest available team ----------

    public async Task<ServiceResult<IList<TeamSuggestionDto>>> SuggestTeamsAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).Include(i => i.Category).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<IList<TeamSuggestionDto>>.NotFound("Incident not found.");
        if (!CanManage(caller, incident)) return ServiceResult<IList<TeamSuggestionDto>>.Forbidden("Only the Admin of this event can assign its reports.");

        // Day 19: some report types have no team of their own, so they go to the department that handles them
        var department = EventHero.Domain.Constants.Departments.For(incident.Category!.CategoryName);
        return ServiceResult<IList<TeamSuggestionDto>>.Ok(await NearestFreeAsync(incident,
            t => t.Category!.CategoryName == department));
    }

    // Day 19: to check a report, ANY free group is fine: the closest one goes to look
    public async Task<ServiceResult<IList<TeamSuggestionDto>>> SuggestCheckersAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<IList<TeamSuggestionDto>>.NotFound("Incident not found.");
        if (!CanManage(caller, incident)) return ServiceResult<IList<TeamSuggestionDto>>.Forbidden("Only the Admin of this event can assign its reports.");
        return ServiceResult<IList<TeamSuggestionDto>>.Ok(await NearestFreeAsync(incident, _ => true));
    }


    // The free, active groups of this event that pass the filter, closest to the report first
    private async Task<IList<TeamSuggestionDto>> NearestFreeAsync(Incident incident, System.Linq.Expressions.Expression<Func<FieldTeam, bool>> filter)
    {
        var teams = await _db.FieldTeams
            .Where(t => t.EventId == incident.EventId && t.IsActive && t.Status == TeamStatus.Available)
            .Where(filter)
            .Select(t => new
            {
                t.TeamId,
                t.TeamName,
                CategoryName = t.Category!.CategoryName,
                ZoneName = t.Zone != null ? t.Zone.ZoneName : null,
                ZoneLat = t.Zone != null ? (double?)t.Zone.Latitude : null,
                ZoneLng = t.Zone != null ? (double?)t.Zone.Longitude : null,
                MemberCount = t.Members.Count
            })
            .ToListAsync();

        // Haversine: the distance from the report to each team's zone. Closest first, teams with no zone last.
        var list = teams
            .Select(t => new TeamSuggestionDto
            {
                TeamId = t.TeamId,
                TeamName = t.TeamName,
                CategoryName = t.CategoryName,
                ZoneName = t.ZoneName,
                MemberCount = t.MemberCount,
                DistanceMeters = t.ZoneLat.HasValue
                    ? Math.Round(Geo.DistanceMeters(incident.Latitude, incident.Longitude, t.ZoneLat.Value, t.ZoneLng!.Value))
                    : null
            })
            .OrderBy(t => t.DistanceMeters ?? double.MaxValue)
            .ToList();

        return list;
    }

    public async Task<ServiceResult<AssignmentDto>> CreateAsync(Caller caller, CreateAssignmentRequest request)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == request.IncidentId);
        if (incident == null) return ServiceResult<AssignmentDto>.NotFound("Incident not found.");
        if (!CanManage(caller, incident)) return ServiceResult<AssignmentDto>.Forbidden("Only the Admin of this event can assign its reports.");

        // Rule: only a report that is still waiting for help
        if (incident.Status is not (IncidentStatus.New or IncidentStatus.Approved or IncidentStatus.Assigned))
            return ServiceResult<AssignmentDto>.Fail($"This report is {incident.Status}, so it can't be assigned.");
        // One open Fix task and one open Check task at most (for a critical report both go at the same time)
        var kind = request.Kind;
        if (await _db.Assignments.AnyAsync(a => a.IncidentId == incident.IncidentId && a.Kind == kind
                                             && a.Status != AssignmentStatus.Resolved && a.Status != AssignmentStatus.Cancelled))
            return ServiceResult<AssignmentDto>.Fail(kind == AssignmentKind.Check
                ? "A group is already checking this report."
                : "This report already has a team working on it.");

        var team = await _db.FieldTeams.Include(t => t.Members).FirstOrDefaultAsync(t => t.TeamId == request.TeamId);
        if (team == null || team.EventId != incident.EventId) return ServiceResult<AssignmentDto>.NotFound("Team not found in this event.");
        if (!team.IsActive) return ServiceResult<AssignmentDto>.Fail("This team is not active.");
        if (team.Status != TeamStatus.Available) return ServiceResult<AssignmentDto>.Fail($"This team is {team.Status}. Choose an available team.");
        if (team.Members.Count == 0) return ServiceResult<AssignmentDto>.Fail("This team has no members to receive the task.");

        var now = DateTime.UtcNow;
        var assignment = new Assignment
        {
            IncidentId = incident.IncidentId,
            TeamId = team.TeamId,
            AssignedById = caller.UserId,
            Status = AssignmentStatus.Assigned,
            Kind = kind,
            Notes = request.Notes?.Trim(),
            AssignedAt = now
        };
        _db.Assignments.Add(assignment);

        // The team is now Busy. A Fix makes the report Assigned; a Check does not change the report.
        team.Status = TeamStatus.Busy;
        var oldStatus = incident.Status;
        if (kind == AssignmentKind.Fix)
        {
            incident.Status = IncidentStatus.Assigned;
            incident.UpdatedAt = now;
            AddUpdate(incident.IncidentId, caller.UserId, oldStatus.ToString(), IncidentStatus.Assigned.ToString(), $"{team.TeamName} is on the way");
        }
        else
        {
            AddUpdate(incident.IncidentId, caller.UserId, oldStatus.ToString(), "CheckSent", $"{team.TeamName} went to check it");
        }
        await _db.SaveChangesAsync();

        AddLog(caller.UserId, "AssignmentCreated", assignment.AssignmentId, $"Incident {incident.IncidentId} -> team {team.TeamId} ({team.TeamName})");
        await _db.SaveChangesAsync();

        return ServiceResult<AssignmentDto>.Ok((await GetDtoAsync(assignment.AssignmentId))!);
    }

    // ---------- Part 2: field team updates ----------

    public async Task<ServiceResult<AssignmentDto>> UpdateStatusAsync(Caller caller, int assignmentId, UpdateAssignmentStatusRequest request)
    {
        var assignment = await _db.Assignments.Include(a => a.Incident).Include(a => a.Team)
                                              .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId);
        if (assignment == null) return ServiceResult<AssignmentDto>.NotFound("Task not found.");

        // Only a member of the team that got this task
        if (!await _db.TeamMembers.AnyAsync(m => m.TeamId == assignment.TeamId && m.UserId == caller.UserId))
            return ServiceResult<AssignmentDto>.Forbidden("Only a member of this team can update this task.");

        // Rule: one step forward at a time: Assigned -> Accepted -> OnTheWay -> Arrived -> Resolved
        var from = assignment.Status;
        var to = request.Status!.Value;
        // A check also goes Accepted -> On the way -> Arrived, then the group answers Real or Fake at the spot
        if (assignment.Kind == AssignmentKind.Check && to == AssignmentStatus.Resolved)
            return ServiceResult<AssignmentDto>.Fail("This is a check: you are there, so answer Real or Fake.");
        if (from is AssignmentStatus.Resolved or AssignmentStatus.Cancelled)
            return ServiceResult<AssignmentDto>.Fail($"This task is {from}, so it can't change.");
        if (to == AssignmentStatus.Cancelled || !Enum.IsDefined(to))
            return ServiceResult<AssignmentDto>.Fail("The field team can't use this status.");
        if (to != from + 1)
            return ServiceResult<AssignmentDto>.Fail($"The next step after {from} is {from + 1}.");

        var now = DateTime.UtcNow;
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        assignment.Status = to;
        assignment.UpdatedAt = now;
        if (note != null) assignment.Notes = note;

        // The report moves too: Accepted -> InProgress, Resolved -> Resolved
        var incident = assignment.Incident!;
        if (to == AssignmentStatus.Accepted && assignment.Kind != AssignmentKind.Check && incident.Status == IncidentStatus.Assigned)
        {
            incident.Status = IncidentStatus.InProgress;
            incident.UpdatedAt = now;
        }
        if (to == AssignmentStatus.Resolved)
        {
            assignment.CompletedAt = now;
            incident.Status = IncidentStatus.Resolved;
            incident.ResolvedAt = now;
            incident.UpdatedAt = now;

            // The team is free again (if it has no other open task)
            var otherOpen = await _db.Assignments.AnyAsync(a => a.TeamId == assignment.TeamId && a.AssignmentId != assignment.AssignmentId
                                                             && a.Status != AssignmentStatus.Resolved && a.Status != AssignmentStatus.Cancelled);
            if (!otherOpen && assignment.Team!.Status == TeamStatus.Busy) assignment.Team.Status = TeamStatus.Available;
        }

        AddUpdate(incident.IncidentId, caller.UserId, from.ToString(), to.ToString(), note);
        AddLog(caller.UserId, "AssignmentStatusChanged", assignment.AssignmentId, $"{from} -> {to}" + (note != null ? $": {note}" : ""));
        await _db.SaveChangesAsync();

        return ServiceResult<AssignmentDto>.Ok((await GetDtoAsync(assignmentId))!);
    }

    // ---------- Day 19: check, then fix ----------

    public async Task<ServiceResult<AssignmentDto>> AnswerCheckAsync(Caller caller, int assignmentId, CheckAnswerRequest request)
    {
        var check = await _db.Assignments.Include(a => a.Incident).Include(a => a.Team)
                                         .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId);
        if (check == null) return ServiceResult<AssignmentDto>.NotFound("Task not found.");
        if (!await _db.TeamMembers.AnyAsync(m => m.TeamId == check.TeamId && m.UserId == caller.UserId))
            return ServiceResult<AssignmentDto>.Forbidden("Only a member of this group can answer.");
        // A fix team can also say "nothing here" once it arrived; a real answer on a fix task just means: go on and fix it
        if (check.Kind != AssignmentKind.Check && (request.IsReal == true || check.Status != AssignmentStatus.Arrived))
            return ServiceResult<AssignmentDto>.Fail("This task is not a check. Press \"Arrived\" first, then you can mark it fake.");
        if (check.Status is AssignmentStatus.Resolved or AssignmentStatus.Cancelled)
            return ServiceResult<AssignmentDto>.Fail("This check is already answered.");

        var now = DateTime.UtcNow;
        var isReal = request.IsReal!.Value;
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        var incident = check.Incident!;

        check.CheckIsReal = isReal;
        check.Status = AssignmentStatus.Resolved;
        check.UpdatedAt = now;
        check.CompletedAt = now;
        if (note != null) check.Notes = note;
        await FreeTeamAsync(check);

        if (isReal)
        {
            // Real: the report is confirmed. If the Admin had not approved it yet, it is approved now.
            var old = incident.Status;
            if (incident.Status == IncidentStatus.New) incident.Status = IncidentStatus.Approved;
            incident.UpdatedAt = now;
            AddUpdate(incident.IncidentId, caller.UserId, old.ToString(), "CheckReal",
                $"Confirmed real by {check.Team!.TeamName}" + (note != null ? $": {note}" : ""));
        }
        else if (incident.Status != IncidentStatus.Rejected) // a group at the spot found nothing: false, even if it was marked solved before
        {
            // Fake: the report is rejected, any team sent to fix it is called back, and the sender gets a strike
            var old = incident.Status;
            incident.Status = IncidentStatus.Rejected;
            incident.UpdatedAt = now;
            var fixes = await _db.Assignments.Include(a => a.Team)
                .Where(a => a.IncidentId == incident.IncidentId && a.AssignmentId != check.AssignmentId
                         && a.Status != AssignmentStatus.Resolved && a.Status != AssignmentStatus.Cancelled)
                .ToListAsync();
            foreach (var f in fixes)
            {
                f.Status = AssignmentStatus.Cancelled;
                f.UpdatedAt = now;
                await FreeTeamAsync(f);
            }
            var user = await _db.Users.FindAsync(incident.ReporterId);
            if (user != null)
            {
                // A group stood at the spot and found nothing: a false report, so the account is blocked at once
                user.StrikeCount++;
                user.IsActive = false;
            }
            AddUpdate(incident.IncidentId, caller.UserId, old.ToString(), IncidentStatus.Rejected.ToString(),
                $"False report: {check.Team!.TeamName} went to the spot and found nothing" + (note != null ? $" ({note})" : "") + ". The account that sent it is blocked.");
        }

        AddLog(caller.UserId, "CheckAnswered", check.AssignmentId, isReal ? "Real" : "Fake");
        await _db.SaveChangesAsync();
        return ServiceResult<AssignmentDto>.Ok((await GetDtoAsync(assignmentId))!);
    }

    // The group is free again when it has no other open task
    private async Task FreeTeamAsync(Assignment done)
    {
        var otherOpen = await _db.Assignments.AnyAsync(a => a.TeamId == done.TeamId && a.AssignmentId != done.AssignmentId
                                                         && a.Status != AssignmentStatus.Resolved && a.Status != AssignmentStatus.Cancelled);
        if (!otherOpen && done.Team!.Status == TeamStatus.Busy) done.Team.Status = TeamStatus.Available;
    }

    public async Task<ServiceResult<IList<ReportUpdateDto>>> GetUpdatesAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<IList<ReportUpdateDto>>.NotFound("Incident not found.");

        var allowed = incident.ReporterId == caller.UserId
                   || CanManage(caller, incident)
                   || (caller.IsFieldTeam && await _db.Assignments.AnyAsync(a => a.IncidentId == incidentId && a.Status != AssignmentStatus.Cancelled
                                                       && _db.TeamMembers.Any(m => m.TeamId == a.TeamId && m.UserId == caller.UserId)));
        if (!allowed) return ServiceResult<IList<ReportUpdateDto>>.Forbidden("You can't view this report.");

        var list = await _db.ReportUpdates
            .Where(u => u.IncidentId == incidentId)
            .OrderBy(u => u.CreatedAt)
            .Select(u => new ReportUpdateDto
            {
                UpdateId = u.UpdateId,
                OldStatus = u.OldStatus,
                NewStatus = u.NewStatus,
                Note = u.Note,
                UserId = u.UserId,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        // Day 19: who did each step. A team member shows as the team's name.
        var teamOf = await (from a in _db.Assignments
                            where a.IncidentId == incidentId
                            join m in _db.TeamMembers on a.TeamId equals m.TeamId
                            select new { m.UserId, a.Team!.TeamName }).ToListAsync();
        foreach (var u in list)
            u.By = u.NewStatus == "AiChecked" ? "AI helper"
                 : u.UserId == incident.ReporterId ? (caller.UserId == incident.ReporterId ? "You" : "Visitor")
                 : teamOf.FirstOrDefault(t => t.UserId == u.UserId)?.TeamName ?? "Control room";

        return ServiceResult<IList<ReportUpdateDto>>.Ok(list);
    }

    // ---------- Day 19: "the team is coming" ----------

    public async Task<ServiceResult<bool>> UpdateLocationAsync(Caller caller, int assignmentId, TeamLocationRequest request)
    {
        var task = await _db.Assignments.FirstOrDefaultAsync(a => a.AssignmentId == assignmentId);
        if (task == null) return ServiceResult<bool>.NotFound("Task not found.");
        if (!await _db.TeamMembers.AnyAsync(m => m.TeamId == task.TeamId && m.UserId == caller.UserId))
            return ServiceResult<bool>.Forbidden("This is not your team's task.");
        if (task.Status is AssignmentStatus.Resolved or AssignmentStatus.Cancelled)
            return ServiceResult<bool>.Fail("This task is finished, so your place is not shared any more.");

        task.TeamLatitude = request.Latitude;
        task.TeamLongitude = request.Longitude;
        task.TeamLocationAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }

    public async Task<ServiceResult<TeamLocationDto?>> GetTeamLocationAsync(Caller caller, int incidentId)
    {
        var incident = await _db.Incidents.Include(i => i.Event).FirstOrDefaultAsync(i => i.IncidentId == incidentId);
        if (incident == null) return ServiceResult<TeamLocationDto?>.NotFound("Report not found.");
        if (incident.ReporterId != caller.UserId && !CanManage(caller, incident))
            return ServiceResult<TeamLocationDto?>.Forbidden("You can't see this team.");

        // The open "fix" task first; if there is none, the group going to check it
        var task = await _db.Assignments.Include(a => a.Team)
            .Where(a => a.IncidentId == incidentId && a.Status != AssignmentStatus.Resolved && a.Status != AssignmentStatus.Cancelled)
            .OrderBy(a => a.Kind).ThenByDescending(a => a.AssignedAt)
            .FirstOrDefaultAsync();
        if (task == null) return ServiceResult<TeamLocationDto?>.Ok(null);

        var dto = new TeamLocationDto { TeamName = task.Team!.TeamName, Step = task.Status.ToString() };
        // An old place (over 10 minutes) is not shown: it would only confuse
        if (task.TeamLatitude is double lat && task.TeamLongitude is double lng && task.TeamLocationAt > DateTime.UtcNow.AddMinutes(-10))
        {
            var meters = (int)Math.Round(EventHero.Application.Common.Geo.DistanceMeters(lat, lng, incident.Latitude, incident.Longitude));
            dto.Latitude = lat;
            dto.Longitude = lng;
            dto.At = task.TeamLocationAt;
            dto.Meters = meters;
            dto.Minutes = Math.Max(1, (int)Math.Ceiling(meters / 80.0));
        }
        return ServiceResult<TeamLocationDto?>.Ok(dto);
    }

    // ---------- helpers ----------

    // The report's story, for the control room and the visitor
    private void AddUpdate(int incidentId, int userId, string? oldStatus, string newStatus, string? note) =>
        _db.ReportUpdates.Add(new ReportUpdate
        {
            IncidentId = incidentId,
            UserId = userId,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            Note = note,
            CreatedAt = DateTime.UtcNow
        });

    // Who did what, for checking later
    private void AddLog(int userId, string action, int assignmentId, string details) =>
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = "Assignment",
            EntityId = assignmentId,
            Details = details.Length > 500 ? details[..500] : details,
            CreatedAt = DateTime.UtcNow
        });

    private static bool CanManage(Caller caller, Incident incident) =>
        caller.IsSuperAdmin || (caller.IsAdmin && incident.Event!.AdminUserId == caller.UserId);

    private Task<AssignmentDto?> GetDtoAsync(int id) =>
        Project(_db.Assignments.Where(a => a.AssignmentId == id)).FirstOrDefaultAsync();

    private static IQueryable<AssignmentDto> Project(IQueryable<Assignment> query) =>
        query.Select(a => new AssignmentDto
        {
            AssignmentId = a.AssignmentId,
            Status = a.Status,
            Kind = a.Kind,
            CheckIsReal = a.CheckIsReal,
            Notes = a.Notes,
            AssignedAt = a.AssignedAt,
            UpdatedAt = a.UpdatedAt,
            CompletedAt = a.CompletedAt,
            TeamId = a.TeamId,
            TeamName = a.Team!.TeamName,
            IncidentId = a.IncidentId,
            ReferenceNumber = a.Incident!.ReferenceNumber,
            Title = a.Incident.Title,
            CategoryName = a.Incident.Category!.CategoryName,
            Priority = a.Incident.Priority,
            IncidentStatus = a.Incident.Status,
            ZoneName = a.Incident.Zone != null ? a.Incident.Zone.ZoneName : null,
            LocationDetails = a.Incident.LocationDetails,
            Latitude = a.Incident.Latitude,
            Longitude = a.Incident.Longitude
        });
}

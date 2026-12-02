using System.ComponentModel.DataAnnotations;
using EventHero.Application.Common;
using EventHero.Domain.Enums;

namespace EventHero.Application.Assignments;

// One task, as the field team member sees it
public class AssignmentDto
{
    public int AssignmentId { get; set; }
    public AssignmentStatus Status { get; set; }
    public AssignmentKind Kind { get; set; }      // Day 19: Fix or Check
    public bool? CheckIsReal { get; set; }        // Day 19: the answer of a Check
    public string? Notes { get; set; }
    public DateTime AssignedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public int TeamId { get; set; }
    public string TeamName { get; set; } = "";

    // The report to go to
    public int IncidentId { get; set; }
    public string ReferenceNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public IncidentPriority Priority { get; set; }
    public IncidentStatus IncidentStatus { get; set; }
    public string? ZoneName { get; set; }
    public string? LocationDetails { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

// ---------- Part 1: nearest available team ----------

// One team the system suggests for a report, closest first
public class TeamSuggestionDto
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string? ZoneName { get; set; }
    public int MemberCount { get; set; }

    // Distance from the report to the team's zone, in meters (null = the team has no zone)
    public double? DistanceMeters { get; set; }
}

// Admin confirms: give this report to this team
public class CreateAssignmentRequest
{
    [Required, Range(1, int.MaxValue)]
    public int? IncidentId { get; set; }

    [Required, Range(1, int.MaxValue)]
    public int? TeamId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    // Day 19: Fix (default) = go and solve it. Check = only go and look if it is real.
    public AssignmentKind Kind { get; set; } = AssignmentKind.Fix;
}

// Day 19: the group sent to check answers: real or fake
public class CheckAnswerRequest
{
    [Required]
    public bool? IsReal { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

// ---------- Part 2: field team updates ----------

// Field team moves the task one step: Accepted -> OnTheWay -> Arrived -> Resolved
public class UpdateAssignmentStatusRequest
{
    [Required]
    public AssignmentStatus? Status { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

// One step in the report's story
public class ReportUpdateDto
{
    public int UpdateId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = "";
    public string? Note { get; set; }
    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Day 19: who did this step, in short words: "You", "Control room", "AI helper" or the team's name
    public string By { get; set; } = "";
}

// Day 19: the team's phone sends where it is while on the way
public class TeamLocationRequest
{
    [Required, Range(-90, 90)]
    public double? Latitude { get; set; }

    [Required, Range(-180, 180)]
    public double? Longitude { get; set; }
}

// Day 19: what the visitor sees: "Medical Group A is 200 m away, about 3 min"
public class TeamLocationDto
{
    public string TeamName { get; set; } = "";
    public string Step { get; set; } = "";          // Accepted / OnTheWay / Arrived ...
    public double? Latitude { get; set; }            // null = the team's phone did not send a place yet
    public double? Longitude { get; set; }
    public DateTime? At { get; set; }
    public int? Meters { get; set; }
    public int? Minutes { get; set; }               // walking, about 80 m a minute in a crowd
}

public interface IAssignmentService
{
    // Day 19: the team's phone sends its place (only while the task is open)
    Task<ServiceResult<bool>> UpdateLocationAsync(Caller caller, int assignmentId, TeamLocationRequest request);

    // Day 19: where the team that fixes this report is now (visitor of the report, or its Admin). Null = no team on the way.
    Task<ServiceResult<TeamLocationDto?>> GetTeamLocationAsync(Caller caller, int incidentId);

    // The tasks of every team the logged-in member belongs to. Open tasks first.
    Task<IList<AssignmentDto>> GetMyAsync(int userId, bool includeFinished);

    // Admin: the available teams of the right type, closest to the report first
    Task<ServiceResult<IList<TeamSuggestionDto>>> SuggestTeamsAsync(Caller caller, int incidentId);

    // Day 19: the free groups of ANY department, closest first (to send one to check the report)
    Task<ServiceResult<IList<TeamSuggestionDto>>> SuggestCheckersAsync(Caller caller, int incidentId);

    // Day 19: the checking group answers: real (the report goes on) or fake (rejected + a strike for the sender)
    Task<ServiceResult<AssignmentDto>> AnswerCheckAsync(Caller caller, int assignmentId, CheckAnswerRequest request);

    // Admin confirms: the report goes to the team, and the team becomes Busy
    Task<ServiceResult<AssignmentDto>> CreateAsync(Caller caller, CreateAssignmentRequest request);

    // Field team member: move the task one step forward (with an optional note)
    Task<ServiceResult<AssignmentDto>> UpdateStatusAsync(Caller caller, int assignmentId, UpdateAssignmentStatusRequest request);

    // The report's story: visitor (own report), Admin of the event, or the team working on it
    Task<ServiceResult<IList<ReportUpdateDto>>> GetUpdatesAsync(Caller caller, int incidentId);
}

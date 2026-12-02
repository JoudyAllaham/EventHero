using EventHero.Application.Ai;
using EventHero.Application.Assignments;
using EventHero.Application.Dashboard;
using EventHero.Application.Events;
using EventHero.Application.Incidents;
using EventHero.Application.LostChildren;
using EventHero.Application.Reviews;
using EventHero.Application.Trust;
using EventHero.Domain.Enums;

namespace EventHero.Web.Models;

// ---------- Day 16: control room ----------

public class ControlRoomViewModel
{
    public IList<EventDto> Events { get; set; } = [];
    public EventDto? Event { get; set; }
    public DashboardDto? Board { get; set; }
    public IList<ReportRow> Reports { get; set; } = [];
    public IList<LostChildDto> LostChildren { get; set; } = [];
    public EventReviewsDto? Reviews { get; set; } // Day 19: the stars of this event
    public IList<Application.Teams.TeamDto> Teams { get; set; } = []; // Day 19: big screen only
}

// One report in the control room list, with what the AI suggests and the closest free teams
public class ReportRow
{
    public IncidentDto Report { get; set; } = new();
    public AiAnalysisDto? CategoryTip { get; set; }   // undecided AI category suggestion
    public AiAnalysisDto? PriorityTip { get; set; }   // undecided AI priority suggestion
    public IList<TeamSuggestionDto> Teams { get; set; } = [];

    // Day 19: the guide. How much to trust it, who can check it, and the report's story so far
    public TrustDto? Trust { get; set; }
    public IList<TeamSuggestionDto> Checkers { get; set; } = [];
    public IList<ReportUpdateDto> Updates { get; set; } = [];

    // Urgent = help goes at the same time as the check (fire, medical, fights: High or Critical)
    public bool IsUrgent => Report.Priority >= IncidentPriority.High;
    // A group was sent to check and has not answered yet
    public bool IsChecking => Updates.LastOrDefault(u => u.NewStatus is "CheckSent" or "CheckReal" or "Rejected")?.NewStatus == "CheckSent";
    public bool IsConfirmed => Trust?.Signals.Any(s => s.Good && s.Text.StartsWith("Confirmed real")) == true;
    public string? CheckingTeam => IsChecking ? Updates.Last(u => u.NewStatus == "CheckSent").Note?.Replace(" went to check it", "") : null;
    public string? FixTeam => Updates.LastOrDefault(u => u.NewStatus == "Assigned")?.Note?.Replace(" is on the way", "");

    // The nearest free group that is not the fix team (so the two can go together)
    public TeamSuggestionDto? BestFix => Teams.FirstOrDefault();
    public TeamSuggestionDto? BestChecker => Checkers.FirstOrDefault(c => c.TeamId != BestFix?.TeamId);

    public bool IsOpen => Report.Status is not (Domain.Enums.IncidentStatus.Resolved or Domain.Enums.IncidentStatus.Closed or Domain.Enums.IncidentStatus.Rejected);
    public bool CanAssign => Report.Status is Domain.Enums.IncidentStatus.New or Domain.Enums.IncidentStatus.Approved;
}

// ---------- Day 16: field team ----------

public class TeamTasksViewModel
{
    public IList<TaskRow> Open { get; set; } = [];
    public IList<AssignmentDto> Finished { get; set; } = [];
}

public class TaskRow
{
    public AssignmentDto Task { get; set; } = new();
    public string? Summary { get; set; }      // the AI's one line (or the fallback)
    public bool SummaryFromAi { get; set; }
    public IList<ReportUpdateDto> Updates { get; set; } = []; // Day 19: times on the small timeline
}

// ---------- Day 19: teams page ----------

public class TeamsPageViewModel
{
    public IList<EventDto> Events { get; set; } = [];
    public EventDto? Event { get; set; }
    // One department (Medical, Security...) with its groups A, B...
    public IList<DepartmentRow> Departments { get; set; } = [];
    public IList<Application.Users.UserDto> FieldUsers { get; set; } = [];
    public EventReviewsDto? Reviews { get; set; }
}

public class DepartmentRow
{
    public string Name { get; set; } = "";
    public IList<GroupRow> Groups { get; set; } = [];
    public int Members => Groups.Sum(g => g.Members.Count);
    public int Free => Groups.Count(g => g.Team.IsActive && g.Team.Status == TeamStatus.Available);
}

public class GroupRow
{
    public Application.Teams.TeamDto Team { get; set; } = new();
    public IList<Application.Teams.TeamMemberDto> Members { get; set; } = [];
    public TeamRatingDto? Rating { get; set; }
}

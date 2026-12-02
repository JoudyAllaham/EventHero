using EventHero.Domain.Enums;

namespace EventHero.Domain.Entities;

// One task: a report given to a team by the Admin
public class Assignment
{
    public int AssignmentId { get; set; }

    public int IncidentId { get; set; }
    public int TeamId { get; set; }

    // The Admin who gave the task
    public int AssignedById { get; set; }

    public AssignmentStatus Status { get; set; } = AssignmentStatus.Assigned;

    // Day 19: Fix = go and solve it. Check = the nearest group (any department) goes to look: is it real?
    public AssignmentKind Kind { get; set; } = AssignmentKind.Fix;

    // Only for a Check: true = real, false = fake, null = not answered yet
    public bool? CheckIsReal { get; set; }

    public string? Notes { get; set; }

    // Day 19: where the team is now (sent from the team's phone while "On the way"),
    // so the visitor sees "the team is 200 m away"
    public double? TeamLatitude { get; set; }
    public double? TeamLongitude { get; set; }
    public DateTime? TeamLocationAt { get; set; }

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Incident? Incident { get; set; }
    public FieldTeam? Team { get; set; }
}

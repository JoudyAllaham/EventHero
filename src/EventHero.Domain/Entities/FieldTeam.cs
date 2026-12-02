using EventHero.Domain.Enums;

namespace EventHero.Domain.Entities;

// A field team of one event, e.g. "Medical Team A - North Stand"
public class FieldTeam
{
    public int TeamId { get; set; }

    public int EventId { get; set; }

    public string TeamName { get; set; } = "";

    // The type of reports this team handles (Medical, Security, Cleaning...)
    public int CategoryId { get; set; }

    // Where the team stands. Used later (Day 11) to find the closest free team.
    public int? ZoneId { get; set; }

    public TeamStatus Status { get; set; } = TeamStatus.Available;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Event? Event { get; set; }
    public Category? Category { get; set; }
    public Zone? Zone { get; set; }
    public List<TeamMember> Members { get; set; } = [];
}

// Many-to-many: a team has many members, and a member can be in more than one team
public class TeamMember
{
    public int TeamId { get; set; }
    public int UserId { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    public FieldTeam? Team { get; set; }
}

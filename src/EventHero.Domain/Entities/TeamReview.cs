namespace EventHero.Domain.Entities;

// Day 19: after a report is resolved, the visitor rates the team (1-5 stars) and can write a short review.
// One review per report. The reviews of an event show how well its teams did.
public class TeamReview
{
    public int ReviewId { get; set; }
    public int IncidentId { get; set; }
    public int EventId { get; set; }
    public int TeamId { get; set; }
    public int ReviewerId { get; set; }

    // 1 to 5
    public int Stars { get; set; }

    // e.g. "They came in 3 minutes and were very kind"
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Incident? Incident { get; set; }
    public Event? Event { get; set; }
    public FieldTeam? Team { get; set; }
}

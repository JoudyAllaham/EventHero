namespace EventHero.Domain.Entities;

// Day 19: the group chat of one report (the "ReportMessages" table).
// The visitor who sent it, the control room and the team working on it talk in one place.
public class ReportMessage
{
    public int MessageId { get; set; }

    public int IncidentId { get; set; }

    // Who wrote it
    public int UserId { get; set; }

    public string Text { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Incident? Incident { get; set; }
}

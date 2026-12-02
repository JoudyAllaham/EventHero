namespace EventHero.Domain.Entities;

// One step in the story of a report (the "ReportUpdates" table).
// The control room and the visitor read these to know what is happening, without phone calls.
// Example: "Assigned to Medical Team A" -> "Accepted" -> "On the way" -> "Arrived" -> "Resolved"
public class ReportUpdate
{
    public int UpdateId { get; set; }

    public int IncidentId { get; set; }

    // Who made the change (Admin or field team member)
    public int UserId { get; set; }

    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = "";

    // A short note, e.g. "Child found, waiting with security at Gate 5"
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Incident? Incident { get; set; }
}

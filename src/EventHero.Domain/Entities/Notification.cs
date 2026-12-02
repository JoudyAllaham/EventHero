namespace EventHero.Domain.Entities;

// One message for one user (the "Notifications" table).
// It pops up live (SignalR) and stays here, so the user can read it later and mark it as read.
public class Notification
{
    public int NotificationId { get; set; }

    public int UserId { get; set; }

    // e.g. "NewReport", "ReportStatus", "TaskAssigned", "TeamProgress"
    public string Type { get; set; } = "";

    public string Title { get; set; } = "";
    public string Message { get; set; } = "";

    // The report it is about (to open it with one click)
    public int? IncidentId { get; set; }

    // Day 14: a photo to show in the pop-up (the lost child's photo). An API address, it needs the token.
    public string? ImageUrl { get; set; }

    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

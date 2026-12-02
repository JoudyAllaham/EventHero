using EventHero.Application.Common;

namespace EventHero.Application.Notifications;

public static class NotificationTypes
{
    public const string NewReport = "NewReport";        // to the Admin
    public const string ReportStatus = "ReportStatus";  // to the visitor
    public const string TaskAssigned = "TaskAssigned";  // to the field team
    public const string TeamProgress = "TeamProgress";  // to the visitor and the Admin
    public const string LostChild = "LostChild";        // Day 14: to EVERY team member and the Admin, with the photo
    public const string ChildFound = "ChildFound";      // Day 14: to the parent and everyone who got the alert
    public const string HeatAlert = "HeatAlert";        // Day 14: to Medical teams and the Admin
}

public class NotificationDto
{
    public int NotificationId { get; set; }
    public string Type { get; set; } = "";
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public int? IncidentId { get; set; }
    public string? ImageUrl { get; set; }   // e.g. the lost child's photo (needs the token to open)
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ---------- Part 1: email ----------

// Sends one email (Brevo). Returns false if it is not set up or fails. Never throws.
public interface IEmailSender
{
    bool IsConfigured { get; }
    Task<bool> SendAsync(string toEmail, string toName, string subject, string html, CancellationToken ct = default);

    // Day 14: does Brevo accept our key? (no email is sent)
    Task<bool> CheckAsync(CancellationToken ct = default);
}

// ---------- Part 2: live pop-ups ----------

// Pushes a notification to a user's open pages right now (SignalR). Made in the API layer.
public interface IRealtimePusher
{
    Task PushAsync(int userId, NotificationDto notification);
}

// What happened -> who gets a pop-up and/or an email.
// All "...Async" event methods are best-effort: a failed email or pop-up never breaks the request.
public interface INotificationService
{
    Task WelcomeAsync(int userId);                    // after register: welcome email
    Task ReportReceivedAsync(int incidentId);         // visitor: "received" email + pop-up; Admin: "new report" pop-up
    Task ReportStatusChangedAsync(int incidentId);    // visitor: status email + pop-up ("resolved" has its own email)
    Task TaskAssignedAsync(int assignmentId);         // field team members: "new task" email + pop-up
    Task TeamProgressAsync(int assignmentId);         // visitor + Admin: "the team is on the way" pop-up

    // Day 14
    Task LostChildAlertAsync(int incidentId);         // EVERY field team member of the event + Admin: pop-up with the photo
    Task ChildFoundAsync(int incidentId);             // parent: pop-up + email; everyone else: "found, stop searching"
    Task HeatAlertAsync(int eventId, double temperatureC, double feelsLikeC); // Medical teams + Admin
    Task ReportMergedAsync(int incidentId);           // visitor: "your report is the same as EH-..., it is handled there"

    Task<IList<NotificationDto>> GetMineAsync(int userId, bool unreadOnly);
    Task<ServiceResult<NotificationDto>> MarkReadAsync(int userId, int notificationId);
    Task<int> MarkAllReadAsync(int userId);
}

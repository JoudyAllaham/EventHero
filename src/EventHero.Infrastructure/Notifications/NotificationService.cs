using System.Net;
using EventHero.Application.Ai;
using EventHero.Application.Common;
using EventHero.Application.Notifications;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EventHero.Infrastructure.Notifications;

public class NotificationService : INotificationService
{
    private readonly EventHeroDbContext _db;
    private readonly IEmailSender _email;
    private readonly IRealtimePusher _push;
    private readonly IDuplicateService _duplicates;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(EventHeroDbContext db, IEmailSender email, IRealtimePusher push,
                               IDuplicateService duplicates, ILogger<NotificationService> logger)
    {
        _db = db;
        _email = email;
        _push = push;
        _duplicates = duplicates;
        _logger = logger;
    }

    // ---------- events ----------

    public Task WelcomeAsync(int userId) => SafeAsync(async () =>
    {
        var user = await _db.Users.FindAsync(userId);
        if (user?.Email == null) return;
        await EmailAsync(user.Email, user.FullName, "Welcome to EventHero",
            $"<p>Hi {E(user.FullName)},</p>" +
            "<p>Your EventHero account is ready. If you see a problem at the event, send a report from the app and our teams will help.</p>");
    });

    public Task ReportReceivedAsync(int incidentId) => SafeAsync(async () =>
    {
        var r = await LoadReportAsync(incidentId);
        if (r == null) return;

        // Visitor: pop-up + email
        await NotifyAsync(r.ReporterId, NotificationTypes.ReportStatus, $"Report {r.Ref} received",
            "We got your report. Our team will check it now.", incidentId);
        await EmailAsync(r.ReporterEmail, r.ReporterName, $"Report {r.Ref} received",
            $"<p>Hi {E(r.ReporterName)},</p><p>We received your report <b>{E(r.Ref)}</b>: \"{E(r.Title)}\".</p>" +
            "<p>We will tell you when its status changes.</p>");

        // Admin of the event: pop-up only. Day 14: it also says if it looks like a report that came just before.
        if (r.AdminUserId.HasValue)
        {
            var dup = await _duplicates.QuickFindAsync(incidentId);
            await NotifyAsync(r.AdminUserId.Value, NotificationTypes.NewReport, $"New report {r.Ref} ({r.Priority})",
                $"{r.Category}: {r.Title}" + (dup != null ? $" - Possible duplicate of {dup}" : ""), incidentId);
        }
    });

    public Task ReportStatusChangedAsync(int incidentId) => SafeAsync(async () =>
    {
        var r = await LoadReportAsync(incidentId);
        if (r == null) return;

        var resolved = r.Status == IncidentStatus.Resolved;
        var text = StatusText(r.Status);

        await NotifyAsync(r.ReporterId, NotificationTypes.ReportStatus, $"Report {r.Ref}: {r.Status}", text, incidentId);

        if (resolved)
            await EmailAsync(r.ReporterEmail, r.ReporterName, $"Your report {r.Ref} was resolved",
                $"<p>Hi {E(r.ReporterName)},</p><p>Good news: your report <b>{E(r.Ref)}</b> (\"{E(r.Title)}\") was <b>resolved</b>.</p>" +
                "<p>Thank you for helping keep the event safe.</p>");
        else
            await EmailAsync(r.ReporterEmail, r.ReporterName, $"Report {r.Ref}: {r.Status}",
                $"<p>Hi {E(r.ReporterName)},</p><p>Your report <b>{E(r.Ref)}</b> is now <b>{r.Status}</b>.</p><p>{E(text)}</p>");
    });

    public Task TaskAssignedAsync(int assignmentId) => SafeAsync(async () =>
    {
        var a = await _db.Assignments
            .Where(x => x.AssignmentId == assignmentId)
            .Select(x => new
            {
                x.IncidentId, x.TeamId, x.Team!.TeamName, x.Notes, x.Kind,
                Ref = x.Incident!.ReferenceNumber, x.Incident.Title, x.Incident.Priority,
                Zone = x.Incident.Zone != null ? x.Incident.Zone.ZoneName : null
            })
            .FirstOrDefaultAsync();
        if (a == null) return;

        // Every member of the team
        var members = await _db.TeamMembers.Where(m => m.TeamId == a.TeamId)
            .Join(_db.Users, m => m.UserId, u => u.Id, (m, u) => new { u.Id, u.Email, u.FullName })
            .ToListAsync();

        var where = a.Zone != null ? $" at {a.Zone}" : "";
        foreach (var m in members)
        {
            if (a.Kind == AssignmentKind.Check)
            {
                // Day 19: only go and look, then answer Real or Fake
                await NotifyAsync(m.Id, NotificationTypes.TaskAssigned, $"Check {a.Ref}: is it real?", $"Go and look: {a.Title}{where}", a.IncidentId);
                continue;
            }
            await NotifyAsync(m.Id, NotificationTypes.TaskAssigned, $"New task {a.Ref} ({a.Priority})", $"{a.Title}{where}", a.IncidentId);
            await EmailAsync(m.Email, m.FullName, $"New task {a.Ref} ({a.Priority})",
                $"<p>Hi {E(m.FullName)},</p><p>{E(a.TeamName)} has a new task: <b>{E(a.Title)}</b>{E(where)}.</p>" +
                (a.Notes != null ? $"<p>Note from the control room: {E(a.Notes)}</p>" : "") +
                "<p>Open the app and accept the task.</p>");
        }
    });

    public Task TeamProgressAsync(int assignmentId) => SafeAsync(async () =>
    {
        var a = await _db.Assignments.Where(x => x.AssignmentId == assignmentId)
            .Select(x => new { x.IncidentId, x.Status, x.Team!.TeamName, x.Kind, x.CheckIsReal })
            .FirstOrDefaultAsync();
        if (a == null) return;

        var r = await LoadReportAsync(a.IncidentId);
        if (r == null) return;

        // Day 19: the answer of a check
        if (a.Kind == AssignmentKind.Check)
        {
            if (a.CheckIsReal == true)
                await NotifyAsync(r.ReporterId, NotificationTypes.TeamProgress, $"Report {r.Ref}", "A staff member confirmed your report. Help is coming.", r.IncidentId);
            else
                await ReportStatusChangedAsync(r.IncidentId); // the visitor is told it was rejected
            if (r.AdminUserId.HasValue)
                await NotifyAsync(r.AdminUserId.Value, NotificationTypes.TeamProgress,
                    $"{a.TeamName} checked {r.Ref}: {(a.CheckIsReal == true ? "REAL" : "FAKE")}",
                    a.CheckIsReal == true ? "Next: send the right team to fix it." : "The report was rejected and the sender got a strike.", r.IncidentId);
            return;
        }

        var step = a.Status switch
        {
            AssignmentStatus.Accepted => "The team accepted your report.",
            AssignmentStatus.OnTheWay => "The team is on the way.",
            AssignmentStatus.Arrived => "The team has arrived.",
            AssignmentStatus.Resolved => "The team solved the problem.",
            _ => $"Task status: {a.Status}."
        };

        // Visitor: like food delivery tracking
        await NotifyAsync(r.ReporterId, NotificationTypes.TeamProgress, $"Report {r.Ref}", step, r.IncidentId);
        // Admin: to follow the team
        if (r.AdminUserId.HasValue)
            await NotifyAsync(r.AdminUserId.Value, NotificationTypes.TeamProgress, $"{a.TeamName}: {a.Status}", $"{r.Ref} {r.Title}", r.IncidentId);

        // When it is solved, the visitor also gets the "resolved" email
        if (a.Status == AssignmentStatus.Resolved) await ReportStatusChangedAsync(r.IncidentId);
    });

    // ---------- Day 14 ----------

    public Task LostChildAlertAsync(int incidentId) => SafeAsync(async () =>
    {
        var c = await _db.LostChildren.Where(x => x.IncidentId == incidentId)
            .Select(x => new
            {
                x.ChildName, x.Age, x.Clothes, x.PhotoImageId, x.Incident!.EventId, x.Incident.ReferenceNumber,
                Zone = x.LastSeenZone != null ? x.LastSeenZone.ZoneName : null,
                x.Incident.Event!.AdminUserId
            })
            .FirstOrDefaultAsync();
        if (c == null) return;

        var title = $"LOST CHILD {c.ReferenceNumber} (Critical)";
        var message = $"{c.ChildName}, {c.Age} years. Wearing: {c.Clothes}." + (c.Zone != null ? $" Last seen: {c.Zone}." : "");
        var photo = c.PhotoImageId.HasValue ? $"api/incidents/{incidentId}/images/{c.PhotoImageId}/file" : null;

        // EVERYONE at the same time: the Admin + every member of every active team of this event
        foreach (var userId in await StaffOfEventAsync(c.EventId, c.AdminUserId))
            await NotifyAsync(userId, NotificationTypes.LostChild, title, message, incidentId, photo);
    });

    public Task ChildFoundAsync(int incidentId) => SafeAsync(async () =>
    {
        var r = await LoadReportAsync(incidentId);
        var c = await _db.LostChildren.Where(x => x.IncidentId == incidentId)
            .Select(x => new { x.ChildName, x.Incident!.EventId }).FirstOrDefaultAsync();
        if (r == null || c == null) return;

        // The parent first
        await NotifyAsync(r.ReporterId, NotificationTypes.ChildFound, $"{c.ChildName} was found!",
            "Our team found your child. Please go to the nearest information point or call the number on your ticket.", incidentId);
        await EmailAsync(r.ReporterEmail, r.ReporterName, $"{c.ChildName} was found",
            $"<p>Hi {E(r.ReporterName)},</p><p><b>{E(c.ChildName)} was found</b> by our team (report {E(r.Ref)}).</p>" +
            "<p>Please go to the nearest information point.</p>");

        // Everyone who was searching can stop
        foreach (var userId in await StaffOfEventAsync(c.EventId, r.AdminUserId))
            await NotifyAsync(userId, NotificationTypes.ChildFound, $"FOUND: {c.ChildName} ({r.Ref})", "You can stop searching.", incidentId);
    });

    public Task HeatAlertAsync(int eventId, double temperatureC, double feelsLikeC) => SafeAsync(async () =>
    {
        var adminId = await _db.Events.Where(e => e.EventId == eventId).Select(e => e.AdminUserId).FirstOrDefaultAsync();

        // Members of the event's Medical teams
        var medical = await _db.TeamMembers
            .Where(m => m.Team!.EventId == eventId && m.Team.IsActive && m.Team.Category!.CategoryName == "Medical")
            .Select(m => m.UserId).Distinct().ToListAsync();
        if (adminId.HasValue && !medical.Contains(adminId.Value)) medical.Add(adminId.Value);

        var title = $"Heat alert: {temperatureC:0}°C";
        var message = $"It feels like {feelsLikeC:0}°C at the venue. Prepare water and shade, and watch for people who feel sick.";
        foreach (var userId in medical)
            await NotifyAsync(userId, NotificationTypes.HeatAlert, title, message, null);
    });

    public Task ReportMergedAsync(int incidentId) => SafeAsync(async () =>
    {
        var r = await LoadReportAsync(incidentId);
        if (r == null) return;
        var mainRef = await _db.Incidents.Where(i => i.IncidentId == incidentId)
            .Select(i => _db.Incidents.Where(m => m.IncidentId == i.DuplicateOfIncidentId).Select(m => m.ReferenceNumber).FirstOrDefault())
            .FirstOrDefaultAsync();

        var text = $"Thank you! Someone already reported the same problem ({mainRef}). Our team is handling it there.";
        await NotifyAsync(r.ReporterId, NotificationTypes.ReportStatus, $"Report {r.Ref}: same as {mainRef}", text, incidentId);
        await EmailAsync(r.ReporterEmail, r.ReporterName, $"Report {r.Ref}: already reported",
            $"<p>Hi {E(r.ReporterName)},</p><p>{E(text)}</p>");
    });

    // The Admin + every member of every active team of the event (each person once)
    private async Task<List<int>> StaffOfEventAsync(int eventId, int? adminUserId)
    {
        var ids = await _db.TeamMembers
            .Where(m => m.Team!.EventId == eventId && m.Team.IsActive)
            .Select(m => m.UserId).Distinct().ToListAsync();
        if (adminUserId.HasValue && !ids.Contains(adminUserId.Value)) ids.Add(adminUserId.Value);
        return ids;
    }

    // ---------- my notifications ----------

    public async Task<IList<NotificationDto>> GetMineAsync(int userId, bool unreadOnly)
    {
        var q = _db.Notifications.Where(n => n.UserId == userId);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        return await q.OrderByDescending(n => n.CreatedAt).Take(100).Select(n => ToDto(n)).ToListAsync();
    }

    public async Task<ServiceResult<NotificationDto>> MarkReadAsync(int userId, int notificationId)
    {
        var n = await _db.Notifications.FindAsync(notificationId);
        if (n == null || n.UserId != userId) return ServiceResult<NotificationDto>.NotFound("Notification not found.");
        if (!n.IsRead)
        {
            n.IsRead = true;
            n.ReadAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        return ServiceResult<NotificationDto>.Ok(ToDto(n));
    }

    public Task<int> MarkAllReadAsync(int userId) =>
        _db.Notifications.Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, DateTime.UtcNow));

    // ---------- helpers ----------

    private record ReportInfo(int IncidentId, string Ref, string Title, string Category, IncidentPriority Priority, IncidentStatus Status,
                              int ReporterId, string? ReporterEmail, string ReporterName, int? AdminUserId);

    private Task<ReportInfo?> LoadReportAsync(int incidentId) =>
        _db.Incidents.Where(i => i.IncidentId == incidentId)
            .Join(_db.Users, i => i.ReporterId, u => u.Id, (i, u) => new ReportInfo(
                i.IncidentId, i.ReferenceNumber, i.Title, i.Category!.CategoryName, i.Priority, i.Status,
                i.ReporterId, u.Email, u.FullName, i.Event!.AdminUserId))
            .FirstOrDefaultAsync();

    // Save it (so it can be read later), then pop it up live
    private async Task NotifyAsync(int userId, string type, string title, string message, int? incidentId, string? imageUrl = null)
    {
        var n = new Notification
        {
            UserId = userId,
            Type = type,
            Title = Cut(title, 100),
            Message = Cut(message, 500),
            IncidentId = incidentId,
            ImageUrl = imageUrl,
            CreatedAt = DateTime.UtcNow
        };
        _db.Notifications.Add(n);
        await _db.SaveChangesAsync();

        try { await _push.PushAsync(userId, ToDto(n)); }
        catch (Exception ex) { _logger.LogWarning(ex, "Live pop-up failed for user {Id}", userId); }
    }

    private async Task EmailAsync(string? to, string name, string subject, string bodyHtml)
    {
        if (string.IsNullOrWhiteSpace(to) || !_email.IsConfigured) return;
        var html = "<div style=\"font-family:Arial,sans-serif;font-size:15px;color:#222\">" + bodyHtml +
                   "<p style=\"color:#888;font-size:12px\">EventHero - safer events together</p></div>";
        await _email.SendAsync(to, name, subject, html);
    }

    // A failed email or pop-up must never break the real work (the report is already saved)
    private async Task SafeAsync(Func<Task> work)
    {
        try { await work(); }
        catch (Exception ex) { _logger.LogWarning(ex, "Notification failed"); }
    }

    private static string StatusText(IncidentStatus s) => s switch
    {
        IncidentStatus.Approved => "Your report was checked and approved.",
        IncidentStatus.Assigned => "A team was sent to help.",
        IncidentStatus.InProgress => "The team is working on it.",
        IncidentStatus.Resolved => "The problem was solved. Thank you!",
        IncidentStatus.Closed => "Your report is closed.",
        IncidentStatus.Rejected => "Your report was not accepted.",
        _ => $"Status: {s}."
    };

    private static NotificationDto ToDto(Notification n) => new()
    {
        NotificationId = n.NotificationId,
        Type = n.Type,
        Title = n.Title,
        Message = n.Message,
        IncidentId = n.IncidentId,
        ImageUrl = n.ImageUrl,
        IsRead = n.IsRead,
        CreatedAt = n.CreatedAt
    };

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? ""); // visitor text is never trusted HTML
    private static string Cut(string s, int max) => s.Length > max ? s[..max] : s;
}

using EventHero.Domain.Enums;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EventHero.Web.Services;

// Short, friendly words for the pages
public static class ViewHelpers
{
    // The "entry pass" code on every report: a small QR-style square made from the report number.
    // The same number always gives the same pattern. It is a look only (not a real QR), so no extra library.
    public static IHtmlContent PassCode(this IHtmlHelper _, string reference)
    {
        const int n = 13;
        var bits = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(reference));
        var sb = new System.Text.StringBuilder();
        sb.Append($"<span class=\"eh-passcode\"><svg class=\"eh-qr\" viewBox=\"0 0 {n} {n}\" aria-hidden=\"true\" focusable=\"false\" shape-rendering=\"crispEdges\">");

        // the three corner squares that make it look like a QR code
        static bool Finder(int x, int y, int ox, int oy)
        {
            int dx = x - ox, dy = y - oy;
            if (dx < 0 || dy < 0 || dx > 4 || dy > 4) return false;
            return dx == 0 || dy == 0 || dx == 4 || dy == 4 || (dx == 2 && dy == 2);
        }
        static bool InFinderArea(int x, int y) =>
            (x <= 5 && y <= 5) || (x >= 7 && y <= 5) || (x <= 5 && y >= 7);

        var i = 0;
        for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                bool on;
                if (InFinderArea(x, y)) on = Finder(x, y, 0, 0) || Finder(x, y, 8, 0) || Finder(x, y, 0, 8);
                else { on = (bits[i / 8 % bits.Length] >> (i % 8) & 1) == 1; i++; }
                if (on) sb.Append($"<rect x=\"{x}\" y=\"{y}\" width=\"1\" height=\"1\"/>");
            }

        sb.Append("</svg><span class=\"eh-code\">").Append(System.Net.WebUtility.HtmlEncode(reference)).Append("</span></span>");
        return new HtmlString(sb.ToString());
    }

    // Day 19: 1-5 stars as real icons (full, half, empty), never emoji
    public static IHtmlContent Stars(this IHtmlHelper _, double value)
    {
        var sb = new System.Text.StringBuilder($"<span class=\"eh-stars\" role=\"img\" aria-label=\"{value:0.0} out of 5 stars\">");
        for (var i = 1; i <= 5; i++)
        {
            var icon = value >= i - 0.25 ? "ti-star-filled" : value >= i - 0.75 ? "ti-star-half-filled" : "ti-star";
            sb.Append($"<i class=\"ti {icon}\" aria-hidden=\"true\"></i>");
        }
        return new HtmlString(sb.Append("</span>").ToString());
    }

    public static string StatusText(this IHtmlHelper _, IncidentStatus s) => s switch
    {
        IncidentStatus.New => "Received",
        IncidentStatus.InProgress => "In progress",
        _ => s.ToString()
    };

    public static string StepText(this IHtmlHelper _, AssignmentStatus s) => s switch
    {
        AssignmentStatus.OnTheWay => "On the way",
        _ => s.ToString()
    };

    // Real icons (Tabler Icons), never emoji
    public static string EventIcon(EventType t) => t switch
    {
        EventType.Match => "ti-ball-football",
        EventType.Concert => "ti-microphone-2",
        EventType.Festival => "ti-confetti",
        EventType.Expo => "ti-presentation",
        EventType.Marathon => "ti-run",
        _ => "ti-calendar-event"
    };

    public static string CategoryIcon(string category) => category switch
    {
        "Medical" => "ti-first-aid-kit",
        "Security" => "ti-shield",
        "Cleaning" => "ti-trash",
        "Lost Person" => "ti-user-search",
        "Crowd / Congestion" => "ti-users-group",
        "Fire or Smoke" => "ti-flame",
        "Facility Damage" => "ti-tool",
        _ => "ti-dots"
    };

    // The visitor's journey: Received -> Approved -> Team sent -> In progress -> Resolved
    public static readonly (IncidentStatus Status, string Label, string Help)[] Journey =
    [
        (IncidentStatus.New, "Received", "We got your report."),
        (IncidentStatus.Approved, "Checked", "The control room checked it."),
        (IncidentStatus.Assigned, "Team sent", "The nearest free team got it."),
        (IncidentStatus.InProgress, "On it", "The team is working on it."),
        (IncidentStatus.Resolved, "Resolved", "The problem was solved.")
    ];

    // The timeline bubbles: one real icon per step (same order as Journey)
    public static readonly string[] JourneyIcons = ["ti-send", "ti-eye-check", "ti-run", "ti-tool", "ti-circle-check"];

    // Day 19: one line of the report's full story, in plain words
    public static string StoryText(string newStatus) => newStatus switch
    {
        "New" => "Report sent",
        "AiChecked" => "AI helper read it",
        "Approved" => "Approved by the control room",
        "CheckSent" => "A group went to check it",
        "CheckReal" => "Checked on the spot: it is real",
        "Assigned" => "Team sent",
        "Accepted" => "Team accepted the task",
        "OnTheWay" => "Team on the way",
        "Arrived" => "Team arrived",
        "InProgress" => "Team working on it",
        "Resolved" => "Solved",
        "Closed" => "Closed",
        "Rejected" => "Not accepted",
        "Cancelled" => "Task cancelled",
        _ => newStatus
    };

    // "4 min", "1 h 20 min": how long a step took
    public static string Took(TimeSpan t) =>
        t.TotalMinutes < 1 ? "less than a minute"
        : t.TotalHours < 1 ? $"{(int)t.TotalMinutes} min"
        : $"{(int)t.TotalHours} h {t.Minutes} min";

    // One clear sentence under the timeline: what is happening now and what comes next
    public static string NowText(IncidentStatus s) => s switch
    {
        IncidentStatus.New => "The control room is checking your report now. Next: a team is sent.",
        IncidentStatus.Approved => "Checked. We are picking the nearest free team now.",
        IncidentStatus.Assigned => "A team is on the way. Next: they start working on it.",
        IncidentStatus.InProgress => "The team is working on it now. Next: resolved.",
        IncidentStatus.Resolved or IncidentStatus.Closed => "Solved. Thank you for helping keep the event safe.",
        _ => "The control room did not accept this report."
    };
}

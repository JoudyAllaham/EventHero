using System.Globalization;
using EventHero.Application.Dashboard;
using EventHero.Domain.Enums;

namespace EventHero.Application.Analytics;

// The few columns of a report that the numbers need (times are already in local time)
public record ReportFact(string Category, IncidentPriority Priority, IncidentStatus Status, string? Zone, DateTime CreatedAt);

// The few columns of a task. ArrivedAt / CompletedAt are null if the team did not reach that step.
public record TaskFact(int TeamId, DateTime AssignedAt, DateTime? ArrivedAt, DateTime? CompletedAt);

// Only math, no database: easy to read and easy to test (Day 18)
public static class AnalyticsCalculator
{
    public static bool IsResolved(IncidentStatus s) => s is IncidentStatus.Resolved or IncidentStatus.Closed;

    public static void Fill(AnalyticsDto dto, IReadOnlyList<ReportFact> reports)
    {
        dto.Total = reports.Count;
        dto.Resolved = reports.Count(r => IsResolved(r.Status));
        dto.Rejected = reports.Count(r => r.Status == IncidentStatus.Rejected);
        dto.Unresolved = dto.Total - dto.Resolved - dto.Rejected;

        dto.ByCategory = CountBy(reports, r => r.Category);
        dto.ByZone = CountBy(reports.Where(r => r.Zone != null), r => r.Zone!);

        // Fixed order, also the empty ones: Critical, High, Medium, Low
        dto.ByPriority = Enum.GetValues<IncidentPriority>().OrderByDescending(p => p)
            .Select(p => new CountItem(p.ToString(), reports.Count(r => r.Priority == p))).ToList();

        dto.ByHour = Enumerable.Range(0, 24)
            .Select(h => new CountItem(h.ToString("00"), reports.Count(r => r.CreatedAt.Hour == h))).ToList();

        dto.Monthly = reports.GroupBy(r => new DateTime(r.CreatedAt.Year, r.CreatedAt.Month, 1))
            .OrderBy(g => g.Key)
            .Select(g => new MonthItem(g.Key.ToString("yyyy-MM", CultureInfo.InvariantCulture), g.Count(), g.Count(r => IsResolved(r.Status))))
            .ToList();
    }

    public static TeamPerformanceDto Team(int teamId, string teamName, IReadOnlyList<TaskFact> tasks) => new()
    {
        TeamId = teamId,
        TeamName = teamName,
        Tasks = tasks.Count,
        Resolved = tasks.Count(t => t.CompletedAt != null),
        AvgResponseMinutes = Average(tasks.Where(t => t.ArrivedAt != null).Select(t => (t.ArrivedAt!.Value - t.AssignedAt).TotalMinutes)),
        AvgResolveMinutes = Average(tasks.Where(t => t.CompletedAt != null).Select(t => (t.CompletedAt!.Value - t.AssignedAt).TotalMinutes))
    };

    private static double? Average(IEnumerable<double> minutes)
    {
        var list = minutes.ToList();
        return list.Count == 0 ? null : Math.Round(list.Average(), 1);
    }

    private static List<CountItem> CountBy(IEnumerable<ReportFact> reports, Func<ReportFact, string> key) =>
        reports.GroupBy(key).Select(g => new CountItem(g.Key, g.Count()))
               .OrderByDescending(c => c.Count).ThenBy(c => c.Name).ToList();
}

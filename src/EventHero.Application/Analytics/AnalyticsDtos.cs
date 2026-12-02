using EventHero.Application.Common;
using EventHero.Application.Dashboard;

namespace EventHero.Application.Analytics;

// One month: how many reports came, and how many of them were solved
public record MonthItem(string Month, int Total, int Resolved);

// How one team works. Minutes are null when the team has no finished step yet.
public class TeamPerformanceDto
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = "";
    public int Tasks { get; set; }
    public int Resolved { get; set; }
    public double? AvgResponseMinutes { get; set; } // from "assigned" to "arrived"
    public double? AvgResolveMinutes { get; set; }  // from "assigned" to "resolved"
}

// Every number of the analytics page
public class AnalyticsDto
{
    public int? EventId { get; set; }
    public string EventName { get; set; } = "All my events";
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    public int Total { get; set; }
    public int Resolved { get; set; }   // Resolved + Closed
    public int Unresolved { get; set; } // still open
    public int Rejected { get; set; }

    public IList<CountItem> ByCategory { get; set; } = [];
    public IList<CountItem> ByPriority { get; set; } = [];
    public IList<CountItem> ByZone { get; set; } = [];
    public IList<CountItem> ByHour { get; set; } = []; // always 24 items: 00 .. 23
    public IList<MonthItem> Monthly { get; set; } = [];
    public IList<TeamPerformanceDto> Teams { get; set; } = [];
}

// A ready file to download
public record ExportFile(byte[] Content, string ContentType, string FileName);

public interface IAnalyticsService
{
    Task<ServiceResult<AnalyticsDto>> GetAsync(Caller caller, int? eventId);
    Task<ServiceResult<ExportFile>> ExportAsync(Caller caller, int? eventId, string format); // "csv" or "pdf"
}

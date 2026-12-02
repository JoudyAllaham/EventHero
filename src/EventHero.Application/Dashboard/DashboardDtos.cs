using EventHero.Application.Common;
using EventHero.Application.Incidents;
using EventHero.Application.Weather;

namespace EventHero.Application.Dashboard;

// Everything the control room needs on one screen
public class DashboardDto
{
    public int? EventId { get; set; } // null = all my events

    // Report counters
    public int TotalReports { get; set; }
    public int NewReports { get; set; }
    public int InProgressReports { get; set; } // Approved + Assigned + InProgress
    public int ResolvedReports { get; set; }   // Resolved + Closed
    public int RejectedReports { get; set; }
    public int OpenCriticalReports { get; set; }
    public int OpenLostPersonReports { get; set; }
    public int ReportsToday { get; set; }

    // Team counters
    public int AvailableTeams { get; set; }
    public int BusyTeams { get; set; }

    // Small charts
    public IList<CountItem> ByCategory { get; set; } = [];
    public IList<CountItem> ByZone { get; set; } = [];

    // The latest 10 reports
    public IList<IncidentDto> LatestReports { get; set; } = [];

    // Day 14: the weather at the venue (only when one event is chosen)
    public WeatherDto? Weather { get; set; }
}

public record CountItem(string Name, int Count);

public interface IDashboardService
{
    Task<ServiceResult<DashboardDto>> GetAsync(Caller caller, int? eventId);
}

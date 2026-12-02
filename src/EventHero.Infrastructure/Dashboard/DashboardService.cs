using EventHero.Application.Common;
using EventHero.Application.Dashboard;
using EventHero.Application.Incidents;
using EventHero.Application.Weather;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Dashboard;

public class DashboardService : IDashboardService
{
    private readonly EventHeroDbContext _db;
    private readonly IIncidentService _incidents;
    private readonly IWeatherService _weather;

    public DashboardService(EventHeroDbContext db, IIncidentService incidents, IWeatherService weather)
    {
        _db = db;
        _incidents = incidents;
        _weather = weather;
    }

    public async Task<ServiceResult<DashboardDto>> GetAsync(Caller caller, int? eventId)
    {
        if (eventId.HasValue)
        {
            var ev = await _db.Events.FindAsync(eventId.Value);
            if (ev == null) return ServiceResult<DashboardDto>.NotFound("Event not found.");
            if (!caller.IsSuperAdmin && ev.AdminUserId != caller.UserId)
                return ServiceResult<DashboardDto>.Forbidden("You can see the dashboard of your own event only.");
        }

        // Only the reports and teams of my event(s)
        var reports = caller.IsSuperAdmin ? _db.Incidents : _db.Incidents.Where(i => i.Event!.AdminUserId == caller.UserId);
        var teams = caller.IsSuperAdmin ? _db.FieldTeams : _db.FieldTeams.Where(t => t.Event!.AdminUserId == caller.UserId);
        if (eventId.HasValue)
        {
            reports = reports.Where(i => i.EventId == eventId);
            teams = teams.Where(t => t.EventId == eventId);
        }

        // Count per status in ONE query (GroupBy), instead of one query per number
        var byStatus = await reports.GroupBy(i => i.Status)
                                    .Select(g => new { Status = g.Key, Count = g.Count() })
                                    .ToDictionaryAsync(x => x.Status, x => x.Count);
        int CountOf(params IncidentStatus[] statuses) => statuses.Sum(s => byStatus.GetValueOrDefault(s));

        var open = reports.Where(i => i.Status != IncidentStatus.Resolved
                                   && i.Status != IncidentStatus.Closed
                                   && i.Status != IncidentStatus.Rejected);
        var todayStart = DateTime.UtcNow.Date;

        var dto = new DashboardDto
        {
            EventId = eventId,
            TotalReports = byStatus.Values.Sum(),
            NewReports = CountOf(IncidentStatus.New),
            InProgressReports = CountOf(IncidentStatus.Approved, IncidentStatus.Assigned, IncidentStatus.InProgress),
            ResolvedReports = CountOf(IncidentStatus.Resolved, IncidentStatus.Closed),
            RejectedReports = CountOf(IncidentStatus.Rejected),
            OpenCriticalReports = await open.CountAsync(i => i.Priority == IncidentPriority.Critical),
            OpenLostPersonReports = await open.CountAsync(i => i.Category!.CategoryName == "Lost Person"),
            ReportsToday = await reports.CountAsync(i => i.CreatedAt >= todayStart),

            AvailableTeams = await teams.CountAsync(t => t.IsActive && t.Status == TeamStatus.Available),
            BusyTeams = await teams.CountAsync(t => t.IsActive && t.Status == TeamStatus.Busy),

            ByCategory = (await reports.GroupBy(i => i.Category!.CategoryName)
                                       .Select(g => new { g.Key, Count = g.Count() })
                                       .OrderByDescending(x => x.Count).ToListAsync())
                         .Select(x => new CountItem(x.Key, x.Count)).ToList(),

            ByZone = (await reports.Where(i => i.ZoneId != null)
                                   .GroupBy(i => i.Zone!.ZoneName)
                                   .Select(g => new { g.Key, Count = g.Count() })
                                   .OrderByDescending(x => x.Count).ToListAsync())
                     .Select(x => new CountItem(x.Key, x.Count)).ToList(),

            // The latest 10, using the same search as GET /api/incidents
            LatestReports = (await _incidents.SearchAsync(caller, new IncidentQuery { EventId = eventId, Page = 1, PageSize = 10 })).Items
        };

        // Day 14: the last weather check of this event (saved every 30 minutes by the background service)
        if (eventId.HasValue) dto.Weather = await _weather.GetLatestAsync(eventId.Value);

        return ServiceResult<DashboardDto>.Ok(dto);
    }
}

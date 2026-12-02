using EventHero.Application.Common;
using EventHero.Application.Dashboard;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Dashboard;

public class MapService : IMapService
{
    private readonly EventHeroDbContext _db;

    public MapService(EventHeroDbContext db) => _db = db;

    // ---------- Part 1: pins ----------

    public async Task<ServiceResult<MapDto>> GetMapAsync(Caller caller, int eventId, MapQuery query)
    {
        var ev = await _db.Events.FindAsync(eventId);
        if (ev == null) return ServiceResult<MapDto>.NotFound("Event not found.");
        if (!CanSee(caller, ev)) return ServiceResult<MapDto>.Forbidden("You can see the map of your own event only.");

        var reports = _db.Incidents.Where(i => i.EventId == eventId);
        if (query.Priority.HasValue) reports = reports.Where(i => i.Priority == query.Priority);
        if (query.Status.HasValue) reports = reports.Where(i => i.Status == query.Status);

        var pins = await reports
            .OrderByDescending(i => i.CreatedAt)
            .Take(1000) // enough for one event screen
            .Select(i => new MapPinDto
            {
                IncidentId = i.IncidentId,
                ReferenceNumber = i.ReferenceNumber,
                Title = i.Title,
                CategoryName = i.Category!.CategoryName,
                Priority = i.Priority,
                Status = i.Status,
                ZoneName = i.Zone != null ? i.Zone.ZoneName : null,
                Latitude = i.Latitude,
                Longitude = i.Longitude,
                CreatedAt = i.CreatedAt
            })
            .ToListAsync();

        var zones = await _db.Zones
            .Where(z => z.EventId == eventId && z.IsActive)
            .Select(z => new MapZoneDto(z.ZoneId, z.ZoneName, z.Latitude, z.Longitude))
            .ToListAsync();

        return ServiceResult<MapDto>.Ok(new MapDto
        {
            EventId = ev.EventId,
            EventName = ev.EventName,
            CenterLatitude = ev.CenterLatitude,
            CenterLongitude = ev.CenterLongitude,
            RadiusMeters = ev.RadiusMeters,
            Zones = zones,
            Pins = pins
        });
    }

    // ---------- Part 2: heat ----------

    public async Task<ServiceResult<HeatmapDto>> GetHeatmapAsync(Caller caller, int eventId, int minutes)
    {
        var ev = await _db.Events.FindAsync(eventId);
        if (ev == null) return ServiceResult<HeatmapDto>.NotFound("Event not found.");
        if (!CanSee(caller, ev)) return ServiceResult<HeatmapDto>.Forbidden("You can see the map of your own event only.");

        minutes = Math.Clamp(minutes, 5, 24 * 60);
        var since = DateTime.UtcNow.AddMinutes(-minutes);

        // Only the reports of the last X minutes (not rejected): many close points = a red area
        var recent = await _db.Incidents
            .Where(i => i.EventId == eventId && i.CreatedAt >= since && i.Status != IncidentStatus.Rejected)
            .Select(i => new { i.Latitude, i.Longitude, i.Priority })
            .ToListAsync();

        var points = recent.Select(r => new HeatPointDto(r.Latitude, r.Longitude, Weight(r.Priority))).ToList();

        return ServiceResult<HeatmapDto>.Ok(new HeatmapDto
        {
            EventId = eventId,
            Minutes = minutes,
            ReportCount = points.Count,
            Points = points
        });
    }

    // A more urgent report makes the area hotter
    private static double Weight(IncidentPriority p) => p switch
    {
        IncidentPriority.Critical => 1.0,
        IncidentPriority.High => 0.8,
        IncidentPriority.Medium => 0.6,
        _ => 0.4
    };

    private static bool CanSee(Caller caller, Event ev) =>
        caller.IsSuperAdmin || (caller.IsAdmin && ev.AdminUserId == caller.UserId);
}

using EventHero.Application.Common;
using EventHero.Application.Events;
using EventHero.Domain.Constants;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Data;
using EventHero.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Events;

public class EventService : IEventService
{
    private readonly EventHeroDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public EventService(EventHeroDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    // ---------- Events ----------

    public async Task<IList<EventDto>> GetAllAsync(bool includeInactive)
    {
        var query = includeInactive ? _db.Events : _db.Events.Where(e => e.IsActive);
        return await Project(query.OrderBy(e => e.StartsAt)).ToListAsync();
    }

    public async Task<ServiceResult<EventDto>> GetByIdAsync(int id)
    {
        var dto = await Project(_db.Events.Where(e => e.EventId == id)).FirstOrDefaultAsync();
        return dto == null ? ServiceResult<EventDto>.NotFound("Event not found.") : ServiceResult<EventDto>.Ok(dto);
    }

    public async Task<ServiceResult<EventDto>> CreateAsync(SaveEventRequest request)
    {
        var error = CheckDates(request);
        if (error != null) return ServiceResult<EventDto>.Fail(error);

        var ev = new Event();
        Copy(request, ev);
        _db.Events.Add(ev);
        await _db.SaveChangesAsync();
        return await GetByIdAsync(ev.EventId);
    }

    public async Task<ServiceResult<EventDto>> UpdateAsync(int id, SaveEventRequest request)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev == null) return ServiceResult<EventDto>.NotFound("Event not found.");

        var error = CheckDates(request);
        if (error != null) return ServiceResult<EventDto>.Fail(error);

        Copy(request, ev);
        await _db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<ServiceResult<EventDto>> AssignAdminAsync(int id, int adminUserId)
    {
        var ev = await _db.Events.FindAsync(id);
        if (ev == null) return ServiceResult<EventDto>.NotFound("Event not found.");

        // The chosen user must be an active account with the Admin role
        var user = await _users.FindByIdAsync(adminUserId.ToString());
        if (user == null || !user.IsActive || !await _users.IsInRoleAsync(user, Roles.Admin))
            return ServiceResult<EventDto>.Fail("This user is not an active Admin.");

        ev.AdminUserId = adminUserId;
        await _db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    // ---------- Zones ----------

    public async Task<ServiceResult<IList<ZoneDto>>> GetZonesAsync(int eventId, bool includeInactive)
    {
        if (!await _db.Events.AnyAsync(e => e.EventId == eventId))
            return ServiceResult<IList<ZoneDto>>.NotFound("Event not found.");

        var query = _db.Zones.Where(z => z.EventId == eventId);
        if (!includeInactive) query = query.Where(z => z.IsActive);
        IList<ZoneDto> zones = await query.OrderBy(z => z.ZoneName).Select(z => ToDto(z)).ToListAsync();
        return ServiceResult<IList<ZoneDto>>.Ok(zones);
    }

    public async Task<ServiceResult<ZoneDto>> AddZoneAsync(Caller caller, int eventId, SaveZoneRequest request)
    {
        var ev = await _db.Events.FindAsync(eventId);
        if (ev == null) return ServiceResult<ZoneDto>.NotFound("Event not found.");
        if (!CanManage(caller, ev)) return ServiceResult<ZoneDto>.Forbidden("Only the Admin of this event can change its zones.");

        var error = await CheckZoneAsync(ev, request, null);
        if (error != null) return ServiceResult<ZoneDto>.Fail(error);

        var zone = new Zone { EventId = eventId };
        Copy(request, zone);
        _db.Zones.Add(zone);
        await _db.SaveChangesAsync();
        return ServiceResult<ZoneDto>.Ok(ToDto(zone));
    }

    public async Task<ServiceResult<ZoneDto>> UpdateZoneAsync(Caller caller, int zoneId, SaveZoneRequest request)
    {
        var zone = await _db.Zones.Include(z => z.Event).FirstOrDefaultAsync(z => z.ZoneId == zoneId);
        if (zone == null) return ServiceResult<ZoneDto>.NotFound("Zone not found.");
        if (!CanManage(caller, zone.Event!)) return ServiceResult<ZoneDto>.Forbidden("Only the Admin of this event can change its zones.");

        var error = await CheckZoneAsync(zone.Event!, request, zoneId);
        if (error != null) return ServiceResult<ZoneDto>.Fail(error);

        Copy(request, zone);
        await _db.SaveChangesAsync();
        return ServiceResult<ZoneDto>.Ok(ToDto(zone));
    }

    public async Task<ServiceResult<bool>> DeleteZoneAsync(Caller caller, int zoneId)
    {
        var zone = await _db.Zones.Include(z => z.Event).FirstOrDefaultAsync(z => z.ZoneId == zoneId);
        if (zone == null) return ServiceResult<bool>.NotFound("Zone not found.");
        if (!CanManage(caller, zone.Event!)) return ServiceResult<bool>.Forbidden("Only the Admin of this event can change its zones.");

        // A zone that already has reports is kept (history); it can be turned off instead.
        if (await _db.Incidents.AnyAsync(i => i.ZoneId == zoneId))
            return ServiceResult<bool>.Fail("This zone has reports, so it can't be deleted. Set IsActive to false instead.");

        _db.Zones.Remove(zone);
        await _db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }

    // ---------- helpers ----------

    private static bool CanManage(Caller caller, Event ev) =>
        caller.IsSuperAdmin || (caller.IsAdmin && ev.AdminUserId == caller.UserId);

    private static string? CheckDates(SaveEventRequest r) =>
        r.EndsAt <= r.StartsAt ? "The event must end after it starts." : null;

    private async Task<string?> CheckZoneAsync(Event ev, SaveZoneRequest r, int? zoneId)
    {
        var name = r.ZoneName.Trim();
        if (await _db.Zones.AnyAsync(z => z.EventId == ev.EventId && z.ZoneName == name && z.ZoneId != zoneId))
            return "This event already has a zone with this name.";

        var distance = Geo.DistanceMeters(ev.CenterLatitude, ev.CenterLongitude, r.Latitude!.Value, r.Longitude!.Value);
        if (distance > ev.RadiusMeters)
            return $"The zone is outside the event area ({distance:0} m from the center, the limit is {ev.RadiusMeters} m).";
        return null;
    }

    private static void Copy(SaveEventRequest r, Event ev)
    {
        ev.EventName = r.EventName.Trim();
        ev.Type = Enum.IsDefined(r.Type) ? r.Type : EventType.Other;
        ev.Venue = r.Venue.Trim();
        ev.Description = r.Description?.Trim();
        ev.StartsAt = r.StartsAt!.Value;
        ev.EndsAt = r.EndsAt!.Value;
        ev.CenterLatitude = r.CenterLatitude!.Value;
        ev.CenterLongitude = r.CenterLongitude!.Value;
        ev.RadiusMeters = r.RadiusMeters!.Value;
        ev.IsActive = r.IsActive;
    }

    private static void Copy(SaveZoneRequest r, Zone z)
    {
        z.ZoneName = r.ZoneName.Trim();
        z.Description = r.Description?.Trim();
        z.Latitude = r.Latitude!.Value;
        z.Longitude = r.Longitude!.Value;
        z.IsActive = r.IsActive;
    }

    private static ZoneDto ToDto(Zone z) => new()
    {
        ZoneId = z.ZoneId,
        EventId = z.EventId,
        ZoneName = z.ZoneName,
        Description = z.Description,
        Latitude = z.Latitude,
        Longitude = z.Longitude,
        IsActive = z.IsActive
    };

    private IQueryable<EventDto> Project(IQueryable<Event> query)
    {
        var now = DateTime.UtcNow;
        return query.Select(e => new EventDto
        {
            EventId = e.EventId,
            EventName = e.EventName,
            Type = e.Type,
            Venue = e.Venue,
            Description = e.Description,
            StartsAt = e.StartsAt,
            EndsAt = e.EndsAt,
            CenterLatitude = e.CenterLatitude,
            CenterLongitude = e.CenterLongitude,
            RadiusMeters = e.RadiusMeters,
            AdminUserId = e.AdminUserId,
            AdminName = _db.Users.Where(u => u.Id == e.AdminUserId).Select(u => u.FullName).FirstOrDefault(),
            IsActive = e.IsActive,
            IsRunningNow = e.IsActive && e.StartsAt <= now && now <= e.EndsAt,
            ZoneCount = e.Zones.Count(z => z.IsActive)
        });
    }
}

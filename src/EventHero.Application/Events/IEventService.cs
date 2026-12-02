using EventHero.Application.Common;

namespace EventHero.Application.Events;

public interface IEventService
{
    // Events
    Task<IList<EventDto>> GetAllAsync(bool includeInactive);
    Task<ServiceResult<EventDto>> GetByIdAsync(int id);
    Task<ServiceResult<EventDto>> CreateAsync(SaveEventRequest request);
    Task<ServiceResult<EventDto>> UpdateAsync(int id, SaveEventRequest request);
    Task<ServiceResult<EventDto>> AssignAdminAsync(int id, int adminUserId);

    // Zones of an event
    Task<ServiceResult<IList<ZoneDto>>> GetZonesAsync(int eventId, bool includeInactive);
    Task<ServiceResult<ZoneDto>> AddZoneAsync(Caller caller, int eventId, SaveZoneRequest request);
    Task<ServiceResult<ZoneDto>> UpdateZoneAsync(Caller caller, int zoneId, SaveZoneRequest request);
    Task<ServiceResult<bool>> DeleteZoneAsync(Caller caller, int zoneId);
}

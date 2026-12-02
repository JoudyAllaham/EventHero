using EventHero.Application.Common;

namespace EventHero.Application.Incidents;

public interface IIncidentService
{
    Task<ServiceResult<IncidentDto>> CreateAsync(int reporterId, CreateIncidentRequest request);
    Task<IList<IncidentDto>> GetMyAsync(int reporterId);
    Task<PagedResult<IncidentDto>> SearchAsync(Caller caller, IncidentQuery query);
    Task<ServiceResult<IncidentDto>> GetByIdAsync(Caller caller, int id);
    Task<ServiceResult<IncidentDto>> UpdateAsync(int reporterId, int id, UpdateIncidentRequest request);
    Task<ServiceResult<IncidentDto>> UpdateStatusAsync(Caller caller, int id, UpdateIncidentStatusRequest request);

    // Day 16: the Admin changes the priority from the control room
    Task<ServiceResult<IncidentDto>> UpdatePriorityAsync(Caller caller, int id, UpdateIncidentPriorityRequest request);
    Task<ServiceResult<bool>> DeleteAsync(int reporterId, int id);
}

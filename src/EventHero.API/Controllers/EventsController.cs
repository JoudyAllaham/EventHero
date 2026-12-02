using EventHero.Application.Events;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Events and their zones
[Route("api/events")]
[Authorize]
public class EventsController : ApiControllerBase
{
    private readonly IEventService _events;

    public EventsController(IEventService events) => _events = events;

    /// <summary>List events. Visitors see active events only; admins can add includeInactive=true.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false) =>
        Ok(await _events.GetAllAsync(includeInactive && IsAnyAdmin));

    /// <summary>One event's details.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) =>
        FromResult(await _events.GetByIdAsync(id));

    /// <summary>Super Admin: create an event.</summary>
    [Authorize(Roles = Roles.SuperAdmin)]
    [HttpPost]
    public async Task<IActionResult> Create(SaveEventRequest request) =>
        FromResult(await _events.CreateAsync(request),
            dto => CreatedAtAction(nameof(GetById), new { id = dto.EventId }, dto));

    /// <summary>Super Admin: edit an event.</summary>
    [Authorize(Roles = Roles.SuperAdmin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveEventRequest request) =>
        FromResult(await _events.UpdateAsync(id, request));

    /// <summary>Super Admin: choose the Admin who runs this event.</summary>
    [Authorize(Roles = Roles.SuperAdmin)]
    [HttpPatch("{id:int}/admin")]
    public async Task<IActionResult> AssignAdmin(int id, AssignEventAdminRequest request) =>
        FromResult(await _events.AssignAdminAsync(id, request.AdminUserId!.Value));

    /// <summary>The zones of an event (gates, stands, food court...).</summary>
    [HttpGet("{id:int}/zones")]
    public async Task<IActionResult> GetZones(int id, [FromQuery] bool includeInactive = false) =>
        FromResult(await _events.GetZonesAsync(id, includeInactive && IsAnyAdmin));

    /// <summary>Admin of the event: add a zone. It must be inside the event area.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPost("{id:int}/zones")]
    public async Task<IActionResult> AddZone(int id, SaveZoneRequest request) =>
        FromResult(await _events.AddZoneAsync(CurrentCaller, id, request));
}

[Route("api/zones")]
[Authorize(Roles = Roles.AnyAdmin)]
public class ZonesController : ApiControllerBase
{
    private readonly IEventService _events;

    public ZonesController(IEventService events) => _events = events;

    /// <summary>Admin of the event: edit a zone (or turn it off with isActive = false).</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveZoneRequest request) =>
        FromResult(await _events.UpdateZoneAsync(CurrentCaller, id, request));

    /// <summary>Admin of the event: delete a zone that has no reports.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        FromResult(await _events.DeleteZoneAsync(CurrentCaller, id), _ => NoContent());
}

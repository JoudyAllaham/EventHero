using EventHero.Application.Ai;
using EventHero.Application.Assignments;
using EventHero.Application.Incidents;
using EventHero.Application.Notifications;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Reports from visitors ("incidents" in the project brief)
[Route("api/incidents")]
[Authorize]
public class IncidentsController : ApiControllerBase
{
    private readonly IIncidentService _incidents;
    private readonly IAiAnalysisService _ai;
    private readonly INotificationService _notify;

    public IncidentsController(IIncidentService incidents, IAiAnalysisService ai, INotificationService notify)
    {
        _incidents = incidents;
        _ai = ai;
        _notify = notify;
    }

    /// <summary>Admin: search the reports of my event(s) with filters and pages. Super Admin: all reports.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] IncidentQuery query) =>
        Ok(await _incidents.SearchAsync(CurrentCaller, query));

    /// <summary>Visitor: my own reports, newest first.</summary>
    [Authorize(Roles = Roles.Visitor)]
    [HttpGet("my-reports")]
    public async Task<IActionResult> GetMy() =>
        Ok(await _incidents.GetMyAsync(CurrentUserId));

    /// <summary>One report. A visitor sees only their own; an Admin only their event's.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) =>
        FromResult(await _incidents.GetByIdAsync(CurrentCaller, id));

    /// <summary>The report's story (Assigned, Accepted, On the way...): its visitor, the event's Admin, or the team on it.</summary>
    [HttpGet("{id:int}/updates")]
    public async Task<IActionResult> GetUpdates(int id, [FromServices] IAssignmentService assignments) =>
        FromResult(await assignments.GetUpdatesAsync(CurrentCaller, id));

    /// <summary>Visitor: send a new report. Only during the event and inside its area.</summary>
    [Authorize(Roles = Roles.Visitor)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateIncidentRequest request)
    {
        var result = await _incidents.CreateAsync(CurrentUserId, request);

        // The AI reads the new report automatically (category + priority). If the AI is down, the report is still saved.
        if (result.Succeeded)
        {
            await _ai.TryAnalyzeNewReportAsync(result.Value!.IncidentId);
            // Visitor: "received" email + pop-up. Admin: "new report" pop-up.
            await _notify.ReportReceivedAsync(result.Value.IncidentId);
        }

        return FromResult(result, dto => CreatedAtAction(nameof(GetById), new { id = dto.IncidentId }, dto));
    }

    /// <summary>Visitor: edit my report, only while it is still New.</summary>
    [Authorize(Roles = Roles.Visitor)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateIncidentRequest request) =>
        FromResult(await _incidents.UpdateAsync(CurrentUserId, id, request));

    /// <summary>Admin of the event: move the report to the next status.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateIncidentStatusRequest request)
    {
        var result = await _incidents.UpdateStatusAsync(CurrentCaller, id, request);
        if (result.Succeeded) await _notify.ReportStatusChangedAsync(id); // the visitor is told
        return FromResult(result);
    }

    /// <summary>Admin of the event: change the priority by hand (Low / Medium / High / Critical).</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPatch("{id:int}/priority")]
    public async Task<IActionResult> UpdatePriority(int id, UpdateIncidentPriorityRequest request) =>
        FromResult(await _incidents.UpdatePriorityAsync(CurrentCaller, id, request));

    /// <summary>Visitor: delete my report, only while it is still New.</summary>
    [Authorize(Roles = Roles.Visitor)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        FromResult(await _incidents.DeleteAsync(CurrentUserId, id), _ => NoContent());
}

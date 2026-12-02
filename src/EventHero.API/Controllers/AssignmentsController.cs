using EventHero.Application.Assignments;
using EventHero.Application.Notifications;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Tasks given to field teams
[Route("api/assignments")]
[Authorize]
public class AssignmentsController : ApiControllerBase
{
    private readonly IAssignmentService _assignments;
    private readonly INotificationService _notify;

    public AssignmentsController(IAssignmentService assignments, INotificationService notify)
    {
        _assignments = assignments;
        _notify = notify;
    }

    /// <summary>Admin: the available teams of the right type for a report, closest first (Haversine distance).</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpGet("suggestions")]
    public async Task<IActionResult> Suggest([FromQuery] int incidentId) =>
        FromResult(await _assignments.SuggestTeamsAsync(CurrentCaller, incidentId));

    /// <summary>Day 19, Admin: the free groups of ANY department, closest first, to send one to check the report.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpGet("check-suggestions")]
    public async Task<IActionResult> SuggestCheckers([FromQuery] int incidentId) =>
        FromResult(await _assignments.SuggestCheckersAsync(CurrentCaller, incidentId));

    /// <summary>Day 19, Field Team: answer a check. Real = the report goes on. Fake = rejected, and the sender gets a strike.</summary>
    [Authorize(Roles = Roles.FieldTeam)]
    [HttpPost("{id:int}/check")]
    public async Task<IActionResult> AnswerCheck(int id, CheckAnswerRequest request)
    {
        var result = await _assignments.AnswerCheckAsync(CurrentCaller, id, request);
        if (result.Succeeded) await _notify.TeamProgressAsync(id); // visitor + Admin are told the answer
        return FromResult(result);
    }

    /// <summary>Day 19, Field Team: my phone's place while I go to the report (the visitor sees "200 m away").</summary>
    [Authorize(Roles = Roles.FieldTeam)]
    [HttpPost("{id:int}/location")]
    public async Task<IActionResult> Location(int id, TeamLocationRequest request) =>
        FromResult(await _assignments.UpdateLocationAsync(CurrentCaller, id, request), _ => NoContent());

    /// <summary>Day 19: where the team of a report is now, with the distance and the minutes (visitor of the report or its Admin).</summary>
    [HttpGet("/api/incidents/{incidentId:int}/team-location")]
    public async Task<IActionResult> TeamLocation(int incidentId) =>
        FromResult(await _assignments.GetTeamLocationAsync(CurrentCaller, incidentId), dto => dto == null ? NoContent() : Ok(dto));

    /// <summary>Admin confirms: give the report to a team (Kind = Fix, or Check to only go and look). The team becomes Busy.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateAssignmentRequest request)
    {
        var result = await _assignments.CreateAsync(CurrentCaller, request);
        if (result.Succeeded)
        {
            await _notify.TaskAssignedAsync(result.Value!.AssignmentId);       // the team: "new task"
            await _notify.ReportStatusChangedAsync(result.Value.IncidentId);   // the visitor: "a team was sent"
        }
        return FromResult(result);
    }

    /// <summary>Field Team: my tasks (of all my teams). Add includeFinished=true to see old ones too.</summary>
    [Authorize(Roles = Roles.FieldTeam)]
    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] bool includeFinished = false) =>
        Ok(await _assignments.GetMyAsync(CurrentUserId, includeFinished));

    /// <summary>Field Team: move my task one step: Accepted -> OnTheWay -> Arrived -> Resolved, with an optional note.</summary>
    [Authorize(Roles = Roles.FieldTeam)]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateAssignmentStatusRequest request)
    {
        var result = await _assignments.UpdateStatusAsync(CurrentCaller, id, request);
        if (result.Succeeded) await _notify.TeamProgressAsync(id); // visitor + Admin: "on the way", "arrived"...
        return FromResult(result);
    }
}

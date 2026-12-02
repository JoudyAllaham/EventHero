using EventHero.Application.Teams;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Field teams of an event: the Admin creates them, adds members and sets them Available / Busy
[Route("api/teams")]
[Authorize(Roles = Roles.AnyAdmin)]
public class TeamsController : ApiControllerBase
{
    private readonly ITeamService _teams;

    public TeamsController(ITeamService teams) => _teams = teams;

    /// <summary>The teams of my event(s). Optional: filter by event.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? eventId) =>
        Ok(await _teams.GetAllAsync(CurrentCaller, eventId));

    /// <summary>One team.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) =>
        FromResult(await _teams.GetByIdAsync(CurrentCaller, id));

    /// <summary>Create a team, e.g. "Medical Team A - North Stand".</summary>
    [HttpPost]
    public async Task<IActionResult> Create(SaveTeamRequest request) =>
        FromResult(await _teams.CreateAsync(CurrentCaller, request),
            dto => CreatedAtAction(nameof(GetById), new { id = dto.TeamId }, dto));

    /// <summary>Edit a team.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveTeamRequest request) =>
        FromResult(await _teams.UpdateAsync(CurrentCaller, id, request));

    /// <summary>Set the team Available, Busy or OffDuty.</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, UpdateTeamStatusRequest request) =>
        FromResult(await _teams.SetStatusAsync(CurrentCaller, id, request.Status!.Value));

    /// <summary>The members of a team.</summary>
    [HttpGet("{id:int}/members")]
    public async Task<IActionResult> GetMembers(int id) =>
        FromResult(await _teams.GetMembersAsync(CurrentCaller, id));

    /// <summary>Add a Field Team user to the team.</summary>
    [HttpPost("{id:int}/members")]
    public async Task<IActionResult> AddMember(int id, AddTeamMemberRequest request) =>
        FromResult(await _teams.AddMemberAsync(CurrentCaller, id, request.UserId!.Value));

    /// <summary>Remove a member from the team.</summary>
    [HttpDelete("{id:int}/members/{userId:int}")]
    public async Task<IActionResult> RemoveMember(int id, int userId) =>
        FromResult(await _teams.RemoveMemberAsync(CurrentCaller, id, userId), _ => NoContent());
}

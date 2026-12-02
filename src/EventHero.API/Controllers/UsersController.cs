using System.Security.Claims;
using EventHero.Application.Users;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// User management for the Admin and Super Admin
[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.AnyAdmin)]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users) => _users = users;

    /// <summary>List users. Optional: search by name/email/phone, filter by role.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] string? role) =>
        Ok(await _users.GetAllAsync(search, role));

    /// <summary>One user's details.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await _users.GetByIdAsync(id);
        return user == null ? NotFound(new { error = "User not found." }) : Ok(user);
    }

    /// <summary>Activate or deactivate an account (e.g. a visitor who sends fake reports).</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, UpdateUserStatusRequest request)
    {
        var callerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await _users.SetActiveAsync(id, request.IsActive!.Value, callerId, User.IsInRole(Roles.SuperAdmin));

        if (result.NotFound) return NotFound(new { error = result.Error });
        if (result.Forbidden) return StatusCode(StatusCodes.Status403Forbidden, new { error = result.Error });
        return Ok(result.User);
    }
}

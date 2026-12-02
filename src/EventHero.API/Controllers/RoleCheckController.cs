using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Small endpoints to show that roles work. Each one opens only for its role.
// No token -> 401 Unauthorized. Wrong role -> 403 Forbidden.
[ApiController]
[Route("api/role-check")]
public class RoleCheckController : ControllerBase
{
    [Authorize(Roles = Roles.Visitor)]
    [HttpGet("visitor")]
    public IActionResult VisitorOnly() => Ok("Hello Visitor: you can send and track reports.");

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("admin")]
    public IActionResult AdminOnly() => Ok("Hello Admin: you can review reports and assign teams.");

    [Authorize(Roles = Roles.FieldTeam)]
    [HttpGet("field-team")]
    public IActionResult FieldTeamOnly() => Ok("Hello Field Team: you can see and update your tasks.");

    [Authorize(Roles = Roles.SuperAdmin)]
    [HttpGet("super-admin")]
    public IActionResult SuperAdminOnly() => Ok("Hello Super Admin: you can create events and give each event its Admin.");
}

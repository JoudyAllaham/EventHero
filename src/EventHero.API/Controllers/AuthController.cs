using System.Security.Claims;
using EventHero.Application.Auth;
using EventHero.Application.Notifications;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly INotificationService _notify;

    public AuthController(IAuthService auth, INotificationService notify)
    {
        _auth = auth;
        _notify = notify;
    }

    /// <summary>Visitor creates an account (always gets the Visitor role). A welcome email is sent.</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var result = await _auth.RegisterVisitorAsync(request);
        if (result.Succeeded) await _notify.WelcomeAsync(result.Response!.UserId);
        return ToResponse(result);
    }

    /// <summary>Log in with email + password. Returns an access token (30 min) and a refresh token (7 days).</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await _auth.LoginAsync(request);
        return result.Succeeded ? Ok(result.Response) : Unauthorized(new { errors = result.Errors });
    }

    /// <summary>Get a new access token using the refresh token, without logging in again.</summary>
    [HttpPost("refresh-token")]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var result = await _auth.RefreshAsync(request.RefreshToken);
        return result.Succeeded ? Ok(result.Response) : Unauthorized(new { errors = result.Errors });
    }

    /// <summary>Log out: the refresh token stops working.</summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest request)
    {
        await _auth.LogoutAsync(request.RefreshToken);
        return NoContent();
    }

    /// <summary>My profile: the logged-in user's data (the id comes from the token).</summary>
    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var profile = await _auth.GetProfileAsync(CurrentUserId);
        return profile == null ? NotFound(new { error = "User not found." }) : Ok(profile);
    }

    /// <summary>Edit my profile: name and phone.</summary>
    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request)
    {
        var result = await _auth.UpdateProfileAsync(CurrentUserId, request);
        return result.Succeeded ? Ok(result.Profile) : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Change my password. All my other logins stop working.</summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var result = await _auth.ChangePasswordAsync(CurrentUserId, request);
        return result.Succeeded ? NoContent() : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Admin only: create an account for a field team member.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPost("field-team-users")]
    public async Task<IActionResult> CreateFieldTeamUser(CreateFieldTeamUserRequest request) =>
        ToResponse(await _auth.CreateFieldTeamUserAsync(request));

    // The logged-in user's id, read from the access token
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private IActionResult ToResponse(AuthResult result) =>
        result.Succeeded ? Ok(result.Response) : BadRequest(new { errors = result.Errors });
}

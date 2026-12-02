using System.Security.Claims;
using EventHero.Application.Common;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Shared helpers for our controllers
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    // The logged-in user's id, read from the JWT token
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    protected Caller CurrentCaller => new(CurrentUserId, User.IsInRole(Roles.Admin), User.IsInRole(Roles.SuperAdmin), User.IsInRole(Roles.FieldTeam));

    protected bool IsAnyAdmin => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.SuperAdmin);

    // Turns a service answer into the right HTTP code: 200 / 400 / 403 / 404
    protected IActionResult FromResult<T>(ServiceResult<T> result, Func<T, IActionResult>? onSuccess = null)
    {
        if (result.Succeeded) return onSuccess != null ? onSuccess(result.Value!) : Ok(result.Value);

        var body = new { error = result.Error };
        return result.ErrorType switch
        {
            ServiceError.NotFound => NotFound(body),
            ServiceError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, body),
            _ => BadRequest(body)
        };
    }
}

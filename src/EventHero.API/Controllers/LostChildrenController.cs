using EventHero.Application.LostChildren;
using EventHero.Application.Notifications;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Day 14: lost children. Every minute counts: ALL staff see the child's photo at the same time.
[Route("api/lost-children")]
[Authorize]
public class LostChildrenController : ApiControllerBase
{
    private readonly ILostChildService _children;
    private readonly INotificationService _notify;

    public LostChildrenController(ILostChildService children, INotificationService notify)
    {
        _children = children;
        _notify = notify;
    }

    /// <summary>Parent (Visitor): report a lost child with name, age, clothes, last seen zone and a photo (multipart/form-data).</summary>
    [Authorize(Roles = Roles.Visitor)]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Create([FromForm] CreateLostChildRequest request, IFormFile? photo)
    {
        await using var stream = photo?.OpenReadStream();
        var result = await _children.CreateAsync(CurrentUserId, request,
            photo == null ? null : new LostChildPhoto(photo.FileName, photo.Length, stream!));

        // The alert with the photo goes to every team member of the event and the Admin, right now
        if (result.Succeeded) await _notify.LostChildAlertAsync(result.Value!.IncidentId);

        return FromResult(result, dto => StatusCode(StatusCodes.Status201Created, dto));
    }

    /// <summary>Admin and Field Teams: the children still missing in an event (includeFound=true for all).</summary>
    [Authorize(Roles = Roles.AnyAdmin + "," + Roles.FieldTeam)]
    [HttpGet]
    public async Task<IActionResult> GetForEvent([FromQuery] int eventId, [FromQuery] bool includeFound = false) =>
        FromResult(await _children.GetForEventAsync(CurrentCaller, eventId, includeFound));

    /// <summary>Admin or any Field Team member: the child was found. The parent gets a notification.</summary>
    [Authorize(Roles = Roles.AnyAdmin + "," + Roles.FieldTeam)]
    [HttpPatch("{incidentId:int}/found")]
    public async Task<IActionResult> MarkFound(int incidentId)
    {
        var result = await _children.MarkFoundAsync(CurrentCaller, incidentId);
        if (result.Succeeded) await _notify.ChildFoundAsync(incidentId);
        return FromResult(result);
    }
}

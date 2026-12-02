using EventHero.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// My notifications (all 3 roles). New ones also pop up live through SignalR.
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ApiControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications) => _notifications = notifications;

    /// <summary>My latest notifications, newest first. unreadOnly=true for the unread ones only.</summary>
    [HttpGet]
    public async Task<IActionResult> GetMine([FromQuery] bool unreadOnly = false) =>
        Ok(await _notifications.GetMineAsync(CurrentUserId, unreadOnly));

    /// <summary>Mark one notification as read.</summary>
    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id) =>
        FromResult(await _notifications.MarkReadAsync(CurrentUserId, id));

    /// <summary>Mark all my notifications as read.</summary>
    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllRead() =>
        Ok(new { marked = await _notifications.MarkAllReadAsync(CurrentUserId) });
}

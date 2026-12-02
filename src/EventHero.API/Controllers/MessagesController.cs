using EventHero.Application.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Day 19: the group chat of a report (visitor + control room + the team on it)
[Authorize]
[Route("api/incidents/{id:int}/messages")]
public class MessagesController : ApiControllerBase
{
    private readonly IChatService _chat;
    private readonly IChatPusher _push;
    private readonly ILogger<MessagesController> _logger;

    public MessagesController(IChatService chat, IChatPusher push, ILogger<MessagesController> logger)
    {
        _chat = chat;
        _push = push;
        _logger = logger;
    }

    /// <summary>The chat of one report, oldest first.</summary>
    [HttpGet]
    public async Task<IActionResult> Get(int id) => FromResult(await _chat.GetAsync(CurrentCaller, id));

    /// <summary>Send a message. Everyone in the chat gets it live.</summary>
    [HttpPost]
    public async Task<IActionResult> Send(int id, SendMessageRequest request)
    {
        var result = await _chat.SendAsync(CurrentCaller, id, request);
        if (!result.Succeeded) return FromResult(result);

        var (message, sendTo) = result.Value;
        foreach (var userId in sendTo)
        {
            try { await _push.PushAsync(userId, message); }
            catch (Exception ex) { _logger.LogWarning(ex, "Chat push failed"); } // the message is saved anyway
        }
        return Ok(message);
    }
}

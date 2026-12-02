using EventHero.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EventHero.API.Hubs;

// The live line between the server and every open page (SignalR, over WebSockets).
// The page connects to /hubs/notifications with its JWT token, then just listens for "notification".
// SignalR knows who is who from the token (the NameIdentifier claim), so we can send to ONE user.
[Authorize]
public class NotificationHub : Hub
{
}

// Sends a notification to all open pages of one user
public class SignalRPusher : IRealtimePusher
{
    private readonly IHubContext<NotificationHub> _hub;

    public SignalRPusher(IHubContext<NotificationHub> hub) => _hub = hub;

    public Task PushAsync(int userId, NotificationDto notification) =>
        _hub.Clients.User(userId.ToString()).SendAsync("notification", notification);
}

// Day 19: a new chat message goes to all open pages of one user ("chat")
public class SignalRChatPusher : EventHero.Application.Chat.IChatPusher
{
    private readonly IHubContext<NotificationHub> _hub;

    public SignalRChatPusher(IHubContext<NotificationHub> hub) => _hub = hub;

    public Task PushAsync(int userId, EventHero.Application.Chat.ChatMessageDto message) =>
        _hub.Clients.User(userId.ToString()).SendAsync("chat", message);
}

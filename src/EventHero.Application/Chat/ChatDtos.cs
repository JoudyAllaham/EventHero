using System.ComponentModel.DataAnnotations;
using EventHero.Application.Common;

namespace EventHero.Application.Chat;

// Day 19: the group chat of one report: the visitor, the control room and the team, in one place

public class SendMessageRequest
{
    [Required(ErrorMessage = "Write a message first.")]
    [StringLength(500, MinimumLength = 1)]
    public string? Text { get; set; }
}

public class ChatMessageDto
{
    public int MessageId { get; set; }
    public int IncidentId { get; set; }
    public int UserId { get; set; }

    // "Sara (Visitor)", "Control room", "Medical Group A - Gate 1"
    public string From { get; set; } = "";
    public string Role { get; set; } = "";   // Visitor / Admin / Team: the page colors the bubble
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public interface IChatService
{
    // The messages of a report, oldest first. Only the people in the chat can read it.
    Task<ServiceResult<IList<ChatMessageDto>>> GetAsync(Caller caller, int incidentId);

    // Send a message. Returns the message and who must get it live.
    Task<ServiceResult<(ChatMessageDto Message, IList<int> SendTo)>> SendAsync(Caller caller, int incidentId, SendMessageRequest request);
}

// Pushes a new chat message to the open pages of one user (SignalR "chat")
public interface IChatPusher
{
    Task PushAsync(int userId, ChatMessageDto message);
}


namespace backend.Models;

public class ChatMessage
{
    public int Id { get; set; }

    public int ConversationId { get; set; }

    // User or Assistant
    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    public ChatConversation Conversation { get; set; } = null!;
}

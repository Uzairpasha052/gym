
namespace backend.DTOs.Chat;

public class ChatConversationDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public int MessageCount { get; set; }

    public string? LastMessage { get; set; }
}

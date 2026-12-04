using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.Chat;

public class ChatRequestDto
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Message { get; set; } = null!;

    // Null when starting a new conversation
    public int? ConversationId { get; set; }
}


using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.Chat;

public class CreateChatConversationDto
{
    [StringLength(200)]
    public string? Title { get; set; }
}

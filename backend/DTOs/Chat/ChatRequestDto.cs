using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.Chat;

public class ChatRequestDto
{
    [Required]
    public string Message { get; set; } = null!;
}

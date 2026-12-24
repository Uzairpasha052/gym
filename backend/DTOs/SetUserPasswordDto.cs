using System.ComponentModel.DataAnnotations;

namespace backend.DTOs;

public class SetUserPasswordDto
{
    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;
}

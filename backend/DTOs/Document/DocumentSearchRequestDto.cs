using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.Documents;

public class DocumentSearchRequestDto
{
    [Required]
    [MinLength(3)]
    public string Query { get; set; } = null!;

    [Range(1, 10)]
    public int TopK { get; set; } = 5;

}

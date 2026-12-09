namespace backend.DTOs.Documents;

public class DocumentSearchResultDto
{
    public int DocumentId { get; set; }
    public int ChunkId { get; set; }
    public int ChunkIndex { get; set; }

    public string FileName { get; set; } = null!;
    public string Content { get; set; } = null!;

    public float Score { get; set; }

}

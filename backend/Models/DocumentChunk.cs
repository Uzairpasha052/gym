namespace backend.Models;

public class DocumentChunk
{
    public int Id { get; set; }

    public int DocumentId { get; set; }

    public KnowledgeDocument Document { get; set; } = null!;

    public int ChunkIndex { get; set; }

    public int? PageNumber { get; set; }

    public string Content { get; set; } = null!;

    // Corresponding point ID in Qdrant
    public Guid VectorId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

}

namespace backend.DTOs.Document;

public class DocumentEmbeddingResponseDto
{
    public int DocumentId { get; set; }

    public int TotalChunks { get; set; }

    public int EmbeddingsGenerated { get; set; }

    public int VectorsStored { get; set; }

    public int VectorDimensions { get; set; }

    public string Message { get; set; } = null!;

}

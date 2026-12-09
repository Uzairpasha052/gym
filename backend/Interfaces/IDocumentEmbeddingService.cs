using backend.DTOs.Document;

namespace backend.Interfaces;

public interface IDocumentEmbeddingService
{
    Task<DocumentEmbeddingResponseDto> GenerateAsync(int documentId);
}

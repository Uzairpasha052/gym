using backend.DTOs.Document;

namespace backend.Interfaces;

public interface IDocumentProcessingService
{
    Task<DocumentResponseDto> ProcessAsync(int documentId);
}

using backend.DTOs.Document;

namespace backend.Interfaces;

public interface IDocumentService
{
    Task<DocumentResponseDto> UploadAsync(IFormFile file);

    Task<List<DocumentResponseDto>> GetAllAsync();

    Task<DocumentResponseDto?> GetByIdAsync(int id);

    Task<DocumentContentDto?> GetContentAsync(int id);

    Task DeleteAsync(int id);

}

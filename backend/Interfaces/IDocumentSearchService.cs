using backend.DTOs.Documents;

namespace backend.Interfaces;

public interface IDocumentSearchService
{
    Task<List<DocumentSearchResultDto>> SearchAsync(
        DocumentSearchRequestDto request);

}

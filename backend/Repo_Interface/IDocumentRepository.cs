using backend.Models;

namespace backend.Repo_Interface;

public interface IDocumentRepository
{
    Task<KnowledgeDocument> CreateAsync(KnowledgeDocument document);

    Task<List<KnowledgeDocument>> GetAllAsync();

    Task<KnowledgeDocument?> GetByIdAsync(int id);

    Task<bool> ExistsByHashAsync(string fileHash);

    Task<bool> UpdateAsync(KnowledgeDocument document);

    Task<bool> SoftDeleteAsync(KnowledgeDocument document);

    Task<KnowledgeDocument?> GetByIdForProcessingAsync(int id);

    Task<bool> SaveChunksAsync(KnowledgeDocument document, List<DocumentChunk> chunks);

    Task<List<DocumentChunk>> GetChunksByVectorIdsAsync(List<Guid> vectorIds);
}

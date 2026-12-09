using backend.DTOs.Documents;
using backend.Interfaces;
using backend.Repo_Interface;

namespace backend.Services;

public class DocumentSearchService : IDocumentSearchService
{

    private readonly IOllamaEmbeddingService _embeddingService;
    private readonly IQdrantVectorService _qdrantService;
    private readonly IDocumentRepository _documentRepository;

    public DocumentSearchService(
        IOllamaEmbeddingService embeddingService,
        IQdrantVectorService qdrantService,
        IDocumentRepository documentRepository)
    {
        _embeddingService = embeddingService;
        _qdrantService = qdrantService;
        _documentRepository = documentRepository;
    }

    public async Task<List<DocumentSearchResultDto>> SearchAsync(
        DocumentSearchRequestDto request)
    {

        // 1. Convert question into embedding
        var embeddings = await _embeddingService.GenerateEmbeddingsAsync(
            new List<string> { request.Query });

        var queryVector = embeddings[0];

        // 2. Search similar vectors in Qdrant
        var matches = await _qdrantService.SearchSimilarAsync(
            queryVector,
            request.TopK);

        if (!matches.Any())
            return new List<DocumentSearchResultDto>();

        // 3. Get matching chunks from SQL Server
        var vectorIds = matches
            .Select(x => x.VectorId)
            .ToList();

        var chunks = await _documentRepository
            .GetChunksByVectorIdsAsync(vectorIds);

        // 4. Preserve Qdrant relevance order
        var chunkLookup = chunks.ToDictionary(c => c.VectorId);

        var results = new List<DocumentSearchResultDto>();

        foreach (var match in matches)
        {
            if (!chunkLookup.TryGetValue(match.VectorId, out var chunk))
                continue;

            results.Add(new DocumentSearchResultDto
            {
                DocumentId = chunk.DocumentId,
                ChunkId = chunk.Id,
                ChunkIndex = chunk.ChunkIndex,
                FileName = chunk.Document.FileName,
                Content = chunk.Content,
                Score = match.Score
            });
        }

        return results;

    }

}

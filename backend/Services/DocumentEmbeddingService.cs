using backend.DTOs.Document;
using backend.Interfaces;
using backend.Repo_Interface;

namespace backend.Services;

public class DocumentEmbeddingService : IDocumentEmbeddingService
{
    private readonly IDocumentRepository _repository;
    private readonly IOllamaEmbeddingService _ollama;
    private readonly IQdrantVectorService _qdrant;

    public DocumentEmbeddingService(
        IDocumentRepository repository,
        IOllamaEmbeddingService ollama,
        IQdrantVectorService qdrant)
    {
        _repository = repository;
        _ollama = ollama;
        _qdrant = qdrant;
    }

    public async Task<DocumentEmbeddingResponseDto> GenerateAsync(int documentId)
    {
        var document = await _repository.GetByIdForProcessingAsync(documentId);

        if (document == null)
            throw new KeyNotFoundException("Document not found.");

        if (document.Chunks == null || document.Chunks.Count == 0)
            throw new InvalidOperationException(
                "This document has no chunks. Process it first.");

        var chunks = document.Chunks
            .OrderBy(x => x.ChunkIndex)
            .ToList();

        var texts = chunks
            //.OrderBy(x => x.ChunkIndex)
            .Select(x => x.Content)
            .ToList();

        var embeddings = await _ollama.GenerateEmbeddingsAsync(texts);

        await _qdrant.StoreDocumentChunksAsync(
            document.Id,
            document.FileName,
            chunks.Select(x => x.Id).ToList(),
            texts,
            embeddings,
            chunks.Select(x => x.VectorId).ToList()
        );

        document.Status = "Indexed";
        document.ProcessedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(document);

        return new DocumentEmbeddingResponseDto
        {
            DocumentId = document.Id,
            TotalChunks = texts.Count,
            EmbeddingsGenerated = embeddings.Count,
            VectorsStored = embeddings.Count,
            VectorDimensions = embeddings[0].Length,
            Message = "Ollama successfully generated embeddings."
        };
    }

}

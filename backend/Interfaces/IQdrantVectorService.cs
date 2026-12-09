namespace backend.Interfaces;

public interface IQdrantVectorService
{
    Task EnsureCollectionAsync();

    Task StoreDocumentChunksAsync(
        int documentId,
        string fileName,
        List<int> chunkIds,
        List<string> contents,
        List<float[]> embeddings,
        List<Guid> vectorIds);

    Task<List<(Guid VectorId, float Score)>> SearchSimilarAsync(
        float[] queryVector, int limit);
}

using backend.Interfaces;

using Qdrant.Client;
using Qdrant.Client.Grpc;


namespace backend.Services;

public class QdrantVectorService : IQdrantVectorService
{
    private readonly QdrantClient _client;
    private readonly IConfiguration _configuration;
    private readonly int _vectorSize;
    private readonly string _collectionName;

    public QdrantVectorService(
        QdrantClient client,
        IConfiguration configuration)
    {
        _client = client;
        //_configuration = configuration;
        _collectionName =
           configuration["Rag:Qdrant:CollectionName"]
           ?? "gym_knowledge";

        _vectorSize =
            configuration.GetValue<int>(
                "Rag:Qdrant:VectorSize", 1024);
    }

    public async Task EnsureCollectionAsync()
    {
        string collectionName =
            _configuration["Rag:Qdrant:CollectionName"]
            ?? "gym_knowledge";

        int vectorSize =
            _configuration.GetValue<int>(
                "Rag:Qdrant:VectorSize", 1024);

        bool exists = await _client.CollectionExistsAsync(
            collectionName);

        if (!exists)
        {
            await _client.CreateCollectionAsync(
                collectionName,
                new VectorParams
                {
                    Size = (ulong)vectorSize,
                    Distance = Distance.Cosine
                });
        }
    }

    public async Task StoreDocumentChunksAsync(
        int documentId,
        string fileName,
        List<int> chunkIds,
        List<string> contents,
        List<float[]> embeddings,
        List<Guid> vectorIds)
    {

        if (chunkIds.Count != contents.Count ||
            contents.Count != embeddings.Count ||
            embeddings.Count != vectorIds.Count)
        {
            throw new ArgumentException(
                "Chunk and embedding counts do not match.");
        }

        await EnsureCollectionAsync();

        string collectionName =
           _configuration["Rag:Qdrant:CollectionName"]
           ?? "gym_knowledge";

        int vectorSize =
            _configuration.GetValue<int>(
                "Rag:Qdrant:VectorSize", 1024);

        var points = new List<PointStruct>();

        for (int i = 0; i < embeddings.Count; i++)
        {
            if (embeddings[i].Length != vectorSize)
            {
                throw new InvalidOperationException(
                    $"Invalid vector dimensions for chunk {chunkIds[i]}.");
            }

            var point = new PointStruct
            {
                Id = vectorIds[i],
                Vectors = embeddings[i],
                Payload =
                {
                    ["documentId"] = documentId,
                    ["chunkId"] = chunkIds[i],
                    ["chunkIndex"] = i,
                    ["fileName"] = fileName,
                    ["content"] = contents[i]
                }
            };

            points.Add(point);
        }

        await _client.UpsertAsync(collectionName, points);


    }


    public async Task<List<(Guid VectorId, float Score)>> SearchSimilarAsync(
    float[] queryVector,
    int limit)
    {
        if (queryVector.Length != _vectorSize)
            throw new ArgumentException("Invalid vector dimensions.");

        var points = await _client.SearchAsync(
            _collectionName,
            queryVector,
            limit: (uint)limit);

        var results = new List<(Guid VectorId, float Score)>();

        foreach (var point in points)
        {
            if (Guid.TryParse(point.Id.Uuid, out var vectorId))
            {
                results.Add((vectorId, point.Score));
            }
        }

        return results;
    }


}

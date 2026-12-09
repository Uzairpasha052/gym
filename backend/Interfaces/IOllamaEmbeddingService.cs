namespace backend.Interfaces;

public interface IOllamaEmbeddingService
{
    Task<List<float[]>> GenerateEmbeddingsAsync(List<string> texts);
}

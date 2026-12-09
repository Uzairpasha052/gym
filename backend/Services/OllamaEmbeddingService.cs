using backend.Interfaces;
using System.Text.Json.Serialization;

namespace backend.Services;

public class OllamaEmbeddingService : IOllamaEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public OllamaEmbeddingService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }


    public async Task<List<float[]>> GenerateEmbeddingsAsync(
       List<string> texts)
    {
        if (texts == null || texts.Count == 0)
            throw new ArgumentException("No text provided.");

        string model = _configuration["Rag:Ollama:Model"] ?? "qwen3-embedding:0.6b";

        var request = new
        {
            model,
            input = texts
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "api/embed",
            request);

        if (!response.IsSuccessStatusCode)
        {
            string error = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException($"Ollama embedding failed: {error}");
        }

        var result = await response.Content
            .ReadFromJsonAsync<OllamaEmbeddingResponse>();

        if (result?.Embeddings == null ||
            result.Embeddings.Count != texts.Count)
        {
            throw new InvalidOperationException(
                "Ollama returned an invalid embedding response.");
        }

        foreach (var embedding in result.Embeddings)
        {
            if (embedding.Length != 1024)
            {
                throw new InvalidOperationException(
                    $"Expected 1024 dimensions but received {embedding.Length}.");
            }
        }

        return result.Embeddings;
    }

    private class OllamaEmbeddingResponse
    {
        [JsonPropertyName("embeddings")]
        public List<float[]> Embeddings { get; set; } = new();
    }


}

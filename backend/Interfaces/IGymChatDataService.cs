namespace backend.Interfaces;

public interface IGymChatDataService
{
    Task<string?> GetRelevantContextAsync(
        string question,
        CancellationToken cancellationToken = default);

}

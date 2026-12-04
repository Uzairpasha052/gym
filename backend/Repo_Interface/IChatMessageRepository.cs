
using backend.Models;
//using global::backend.Models;

namespace backend.Repo_Interface;

public interface IChatMessageRepository
{
    Task<ChatMessage> CreateAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default);

    Task<List<ChatMessage>> GetByConversationIdAsync(
        int conversationId,
        CancellationToken cancellationToken = default);
}

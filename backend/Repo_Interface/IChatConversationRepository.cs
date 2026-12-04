
using backend.Models;
using backend.DTOs.Chat;

namespace backend.Repo_Interface;

public interface IChatConversationRepository
{
    Task<ChatConversation> CreateAsync(
        ChatConversation conversation,
        CancellationToken cancellationToken = default);

    Task<ChatConversation?> GetByIdForUserAsync(
        int conversationId,
        int userId,
        CancellationToken cancellationToken = default);

    Task<List<ChatConversation>> GetUserConversationsAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<List<ChatConversationDto>> GetUserConversationSummariesAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        ChatConversation conversation,
        CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(
        int conversationId,
        int userId,
        CancellationToken cancellationToken = default);
}

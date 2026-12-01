using backend.DTOs.Chat;

namespace backend.Repo_Interface;

public interface IGymChatDataRepository
{
    Task<PlayerMembershipChatDto> GetPlayerMembershipSummaryAsync(
       DateOnly today,
       CancellationToken cancellationToken = default);
}

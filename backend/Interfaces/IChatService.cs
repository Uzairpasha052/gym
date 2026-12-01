using backend.DTOs.Chat;

namespace backend.Interfaces;

public interface IChatService
{
    Task<ChatResponseDto> SendMessageAsync(ChatRequestDto dto, 
        CancellationToken cancellationToken = default);

}

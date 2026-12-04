using backend.Data;
using backend.Models;
using backend.Repo_Interface;
using Microsoft.EntityFrameworkCore;

namespace backend.Repository;

public class ChatMessageRepository(AppDbContext context) 
    : IChatMessageRepository
{

    public async Task<ChatMessage> CreateAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default)
    {
        await context.ChatMessages.AddAsync(
            message, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return message;
    }

    public Task<List<ChatMessage>> GetByConversationIdAsync(
        int conversationId,
        CancellationToken cancellationToken = default)
    {
        return context.ChatMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);
    }

}

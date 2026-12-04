using backend.Data;
using backend.Models;
using backend.DTOs.Chat;
using backend.Repo_Interface;
using Microsoft.EntityFrameworkCore;

namespace backend.Repository;

public class ChatConversationRepository(AppDbContext context)
    : IChatConversationRepository
{
    public async Task<ChatConversation> CreateAsync(
        ChatConversation conversation,
        CancellationToken cancellationToken = default)
    {
        await context.ChatConversations.AddAsync(
            conversation, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return conversation;
    }

    public Task<ChatConversation?> GetByIdForUserAsync(
        int conversationId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        return context.ChatConversations
            .AsNoTracking()
            .FirstOrDefaultAsync(
                c => c.Id == conversationId
                  && c.UserId == userId
                  && !c.IsDeleted,
                cancellationToken);
    }

    public Task<List<ChatConversation>> GetUserConversationsAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return context.ChatConversations
            .AsNoTracking()
            .Where(c => c.UserId == userId && !c.IsDeleted)
            .OrderByDescending(c => c.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<List<ChatConversationDto>> GetUserConversationSummariesAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return context.ChatConversations
            .AsNoTracking()
            .Where(c => c.UserId == userId && !c.IsDeleted)
            .OrderByDescending(c => c.UpdatedAt)
            .Take(50)
            .Select(c => new ChatConversationDto
            {
                Id = c.Id,
                Title = c.Title,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                MessageCount = c.Messages.Count(),
                LastMessage = c.Messages
                    .OrderByDescending(m => m.CreatedAt)
                    .ThenByDescending(m => m.Id)
                    .Select(m => m.Content)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        ChatConversation conversation,
        CancellationToken cancellationToken = default)
    {
        context.ChatConversations.Update(conversation);

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> SoftDeleteAsync(
       int conversationId,
       int userId,
       CancellationToken cancellationToken = default)
    {
        var conversation = await context.ChatConversations
            .FirstOrDefaultAsync(
                c => c.Id == conversationId
                  && c.UserId == userId
                  && !c.IsDeleted,
                cancellationToken);

        if (conversation == null)
            return false;

        conversation.IsDeleted = true;
        conversation.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        return true;
    }
}

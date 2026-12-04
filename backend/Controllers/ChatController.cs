using backend.DTOs.Chat;
using backend.Interfaces;
using backend.Helper;
using backend.Repo_Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace backend.Controllers;

[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;
    private readonly ILogger<ChatController> _logger;
    private readonly CurrentUserService _currentUser;
    private readonly IChatConversationRepository _conversationRepository;
    private readonly IChatMessageRepository _messageRepository;

    public ChatController(
        IChatService chatService,
        ILogger<ChatController> logger,
        CurrentUserService currentUser,
        IChatConversationRepository conversationRepository,
        IChatMessageRepository messageRepository)
    {
        _chatService = chatService;
        _logger = logger;
        _currentUser = currentUser;
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
    }

    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations(CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not int userId) return Unauthorized();
        var conversations = await _conversationRepository
            .GetUserConversationSummariesAsync(userId, cancellationToken);
        return Ok(conversations);
    }

    [HttpGet("conversations/{conversationId:int}/messages")]
    public async Task<IActionResult> GetConversationMessages(
        int conversationId,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not int userId) return Unauthorized();
        var conversation = await _conversationRepository.GetByIdForUserAsync(
            conversationId, userId, cancellationToken);
        if (conversation is null)
            return NotFound(new { message = "Conversation not found." });

        var messages = await _messageRepository.GetByConversationIdAsync(
            conversationId, cancellationToken);
        return Ok(messages.Select(message => new ChatMessageDto
        {
            Id = message.Id,
            Role = message.Role,
            Content = message.Content,
            CreatedAt = message.CreatedAt
        }));
    }

    [HttpPost("message")]
    public async Task<IActionResult> SendMessage(
        [FromBody] ChatRequestDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _chatService.SendMessageAsync(
                dto,
                cancellationToken);

            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            // Do not reveal whether a conversation exists for another user.
            return NotFound(new { message = "Conversation not found." });
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Groq API request failed.");

            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = "AI service is currently unavailable." });
        }
        catch (TaskCanceledException ex)
            when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Groq API request timed out.");

            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = "AI service request timed out." });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Chatbot configuration or response error.");

            if (ex.Message.Contains("not configured", StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new { message = "The chatbot is not configured. Set the Groq API key and model in backend configuration." });
            }

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { message = "Unable to process the AI response." });
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Invalid response received from Groq.");

            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { message = "Invalid response received from AI service." });
        }
    }

}

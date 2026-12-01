using backend.DTOs.Chat;
using backend.Interfaces;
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

    public ChatController(
        IChatService chatService,
        ILogger<ChatController> logger)
    {
        _chatService = chatService;
        _logger = logger;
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

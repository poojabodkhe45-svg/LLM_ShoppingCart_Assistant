using CartGenie.Application.AiAssistant;
using Microsoft.AspNetCore.Mvc;

namespace CartGenie.Api.Controllers;

[ApiController]
[Route("api/ai")]
public class AiController : ControllerBase
{
    private readonly IAiAssistantService _aiAssistantService;

    public AiController(IAiAssistantService aiAssistantService)
    {
        _aiAssistantService = aiAssistantService;
    }

    /// <summary>
    /// Core AI shopping assistant endpoint. Runs the full RAG pipeline:
    /// embed prompt -> vector search -> LLM recommendation -> persist turn.
    /// Maintains conversation memory per session id so follow-ups like
    /// "replace the TV with a projector" resolve against prior context.
    /// </summary>
    [HttpPost("chat")]
    public async Task<ActionResult<ChatResponseDto>> Chat([FromBody] ChatMessageRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest("Message cannot be empty.");
        }

        var sessionId = SessionIdResolver.Resolve(Request);
        var response = await _aiAssistantService.ChatAsync(new ChatRequest(sessionId, request.Message), cancellationToken);
        return Ok(response);
    }

    /// <summary>Example prompts shown in the chat widget's suggestion chips.</summary>
    [HttpGet("sample-prompts")]
    public ActionResult<List<SamplePromptDto>> GetSamplePrompts()
    {
        return Ok(_aiAssistantService.GetSamplePrompts());
    }
}

public record ChatMessageRequest(string Message);

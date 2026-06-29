using HomeSpaceApi.Models;
using HomeSpaceApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HomeSpaceApi.Controllers;

[ApiController]
[Authorize]
[Route("api/assistant")]
public sealed class AssistantController(AiAssistantService assistantService) : ControllerBase
{
    [HttpGet("messages")]
    public async Task<ActionResult<IReadOnlyList<AssistantChatMessageDto>>> GetMessages(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        return Ok(await assistantService.GetHistoryAsync(userId.Value, cancellationToken));
    }

    [HttpPost("chat")]
    public async Task<ActionResult<AssistantChatResponse>> Chat(
        AssistantChatRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await assistantService.ReplyAsync(userId.Value, request, cancellationToken);
        return this.ToActionResult(result);
    }
}

using HomeSpaceApi.Hubs;
using HomeSpaceApi.Models;
using HomeSpaceApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HomeSpaceApi.Controllers;

[ApiController]
[Route("api/chats")]
[Authorize]
public sealed class ChatsController(
    ChatService chatService,
    IHubContext<ChatHub> hubContext,
    ILogger<ChatsController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ChatThread>>> GetChats(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        return userId is null ? Unauthorized() : Ok(await chatService.GetChatsAsync(userId.Value, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<ChatThread>> CreateChat(CreateChatRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.ListingId, out var listingId))
        {
            return BadRequest("ListingId must be a valid UUID.");
        }

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await chatService.CreateChatAsync(userId.Value, listingId, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ChatThread>> GetChat(string id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var chatId))
        {
            return this.BadGuid(nameof(id));
        }

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var chat = await chatService.GetChatAsync(chatId, userId.Value, cancellationToken);
        return chat is null ? NotFound() : Ok(chat);
    }

    [HttpGet("{id}/messages")]
    public async Task<ActionResult<IReadOnlyList<ChatMessage>>> GetMessages(string id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var chatId))
        {
            return this.BadGuid(nameof(id));
        }

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var chat = await chatService.GetChatAsync(chatId, userId.Value, cancellationToken);
        return chat is null ? NotFound() : Ok(chat.Messages);
    }

    [HttpPost("{id}/messages")]
    public async Task<ActionResult<ChatThread>> SendMessage(string id, NewChatMessageRequest request)
    {
        if (!Guid.TryParse(id, out var chatId))
        {
            return this.BadGuid(nameof(id));
        }

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await chatService.SendMessageAsync(chatId, userId.Value, request.Text, HttpContext.RequestAborted);
        if (!result.IsSuccess)
        {
            return this.ToActionResult(result);
        }

        try
        {
            await BroadcastChatUpdate(chatId, result.Value!, HttpContext.RequestAborted);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to broadcast chat update for chat {ChatId}.", id);
        }

        return Ok(result.Value);
    }

    private async Task BroadcastChatUpdate(Guid chatId, ChatThread senderThread, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(senderThread.BuyerId, out var buyerId)
            || !Guid.TryParse(senderThread.SellerId, out var sellerId))
        {
            return;
        }

        var buyerThread = await chatService.GetChatSnapshotAsync(chatId, buyerId, cancellationToken);
        var sellerThread = await chatService.GetChatSnapshotAsync(chatId, sellerId, cancellationToken);

        if (buyerThread is not null)
        {
            await hubContext.Clients.User(buyerId.ToString()).SendAsync("ChatUpdated", buyerThread, cancellationToken);
        }

        if (sellerThread is not null)
        {
            await hubContext.Clients.User(sellerId.ToString()).SendAsync("ChatUpdated", sellerThread, cancellationToken);
        }
    }
}

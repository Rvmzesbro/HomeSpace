using HomeSpaceApi.Models;
using HomeSpaceApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HomeSpaceApi.Hubs;

[Authorize]
public sealed class ChatHub(
    ChatService chatService,
    UserPresenceService presence,
    ILogger<ChatHub> logger) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();
        if (presence.MarkOnline(userId, Context.ConnectionId))
        {
            await Clients.All.SendAsync("PresenceChanged", userId.ToString(), true, Context.ConnectionAborted);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.GetUserId();
        if (userId is not null && presence.MarkOffline(userId.Value, Context.ConnectionId))
        {
            await Clients.All.SendAsync("PresenceChanged", userId.Value.ToString(), false, CancellationToken.None);
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinChat(string chatId)
    {
        if (!Guid.TryParse(chatId, out var parsedChatId))
        {
            throw new HubException("Invalid chat id.");
        }

        var userId = GetUserId();
        var chat = await chatService.GetChatAsync(parsedChatId, userId, Context.ConnectionAborted);
        if (chat is null)
        {
            throw new HubException("Chat not found.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, chatId);
        await Clients.Caller.SendAsync("ChatUpdated", chat);
    }

    public async Task<ChatThread> SendMessage(string chatId, string text)
    {
        if (!Guid.TryParse(chatId, out var parsedChatId))
        {
            throw new HubException("Invalid chat id.");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new HubException("Message text cannot be empty.");
        }

        var userId = GetUserId();
        var result = await chatService.SendMessageAsync(parsedChatId, userId, text, Context.ConnectionAborted);
        if (!result.IsSuccess)
        {
            throw new HubException(result.Message ?? "Chat not found.");
        }

        try
        {
            await BroadcastChatUpdate(parsedChatId, result.Value!, Context.ConnectionAborted);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to broadcast chat update for chat {ChatId}.", chatId);
        }

        return result.Value!;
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
            await Clients.User(buyerId.ToString()).SendAsync("ChatUpdated", buyerThread, cancellationToken);
        }

        if (sellerThread is not null)
        {
            await Clients.User(sellerId.ToString()).SendAsync("ChatUpdated", sellerThread, cancellationToken);
        }
    }

    private Guid GetUserId()
    {
        return Context.User?.GetUserId() ?? throw new HubException("Unauthorized.");
    }
}

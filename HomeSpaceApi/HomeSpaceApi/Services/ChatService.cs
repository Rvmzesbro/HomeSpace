using HomeSpaceApi.Data;
using HomeSpaceApi.Data.Entities;
using HomeSpaceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeSpaceApi.Services;

public sealed class ChatService(HomeSpaceDbContext db, UserPresenceService presence)
{
    public async Task<IReadOnlyList<ChatThread>> GetChatsAsync(Guid userId, CancellationToken cancellationToken)
    {
        await DeleteChatsForDeletedListingsAsync(userId, cancellationToken);

        var chats = await QueryWithIncludes()
            .Where(chat => (chat.BuyerId == userId || chat.SellerId == userId) && !chat.Listing.IsDeleted)
            .OrderByDescending(chat => chat.LastMessageAt)
            .AsSplitQuery()
            .ToArrayAsync(cancellationToken);

        return chats
            .Select(chat => DtoMapper.ToChatThread(chat, userId, presence.IsOnline(CounterpartyId(chat, userId))))
            .ToArray();
    }

    public async Task<ChatThread?> GetChatAsync(Guid chatId, Guid userId, CancellationToken cancellationToken)
    {
        if (await DeleteChatForDeletedListingAsync(chatId, userId, cancellationToken))
        {
            return null;
        }

        var chat = await QueryWithIncludes()
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                item => item.Id == chatId
                    && (item.BuyerId == userId || item.SellerId == userId)
                    && !item.Listing.IsDeleted,
                cancellationToken);

        if (chat is null)
        {
            return null;
        }

        MarkIncomingMessagesAsRead(chat, userId);
        await db.SaveChangesAsync(cancellationToken);

        return DtoMapper.ToChatThread(chat, userId, presence.IsOnline(CounterpartyId(chat, userId)));
    }

    public async Task<ServiceResult<ChatThread>> CreateChatAsync(Guid userId, Guid listingId, CancellationToken cancellationToken)
    {
        var listing = await db.Listings
            .Include(item => item.Owner)
            .FirstOrDefaultAsync(item => item.Id == listingId && !item.IsDeleted, cancellationToken);

        if (listing is null)
        {
            return ServiceResult<ChatThread>.Fail(ServiceError.NotFound, "Объявление не найдено.");
        }

        if (listing.OwnerId == userId)
        {
            return ServiceResult<ChatThread>.Fail(ServiceError.Validation, "Нельзя создать чат со своим объявлением.");
        }

        var existing = await QueryWithIncludes()
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                chat => chat.ListingId == listingId && chat.BuyerId == userId && chat.SellerId == listing.OwnerId,
                cancellationToken);

        if (existing is not null)
        {
            return ServiceResult<ChatThread>.Success(
                DtoMapper.ToChatThread(existing, userId, presence.IsOnline(CounterpartyId(existing, userId))));
        }

        var now = DateTimeOffset.UtcNow;
        var chat = new ChatEntity
        {
            Id = Guid.NewGuid(),
            ListingId = listingId,
            BuyerId = userId,
            SellerId = listing.OwnerId,
            CreatedAt = now,
            LastMessageAt = now,
            Messages =
            [
                new MessageEntity
                {
                    Id = Guid.NewGuid(),
                    SenderId = listing.OwnerId,
                    Text = "Чат создан. Напишите продавцу, чтобы договориться о просмотре.",
                    SentAt = now,
                    ReadAt = null
                }
            ]
        };

        db.Chats.Add(chat);
        await db.SaveChangesAsync(cancellationToken);

        var created = await GetChatAsync(chat.Id, userId, cancellationToken);
        return ServiceResult<ChatThread>.Success(created!);
    }

    public async Task<ServiceResult<ChatThread>> SendMessageAsync(Guid chatId, Guid senderId, string text, CancellationToken cancellationToken)
    {
        if (await DeleteChatForDeletedListingAsync(chatId, senderId, cancellationToken))
        {
            return ServiceResult<ChatThread>.Fail(ServiceError.NotFound, "Чат удален, потому что объявление больше не доступно.");
        }

        var chat = await QueryWithIncludes()
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                item => item.Id == chatId
                    && (item.BuyerId == senderId || item.SellerId == senderId)
                    && !item.Listing.IsDeleted,
                cancellationToken);

        if (chat is null)
        {
            return ServiceResult<ChatThread>.Fail(ServiceError.NotFound, "Чат не найден.");
        }

        var now = DateTimeOffset.UtcNow;
        db.Messages.Add(new MessageEntity
        {
            Id = Guid.NewGuid(),
            ChatId = chat.Id,
            SenderId = senderId,
            Text = text.Trim(),
            SentAt = now
        });
        chat.LastMessageAt = now;

        await db.SaveChangesAsync(cancellationToken);

        var updated = await GetChatSnapshotAsync(chat.Id, senderId, cancellationToken);
        return ServiceResult<ChatThread>.Success(updated!);
    }

    public async Task<ChatThread?> GetChatSnapshotAsync(Guid chatId, Guid userId, CancellationToken cancellationToken)
    {
        if (await DeleteChatForDeletedListingAsync(chatId, userId, cancellationToken))
        {
            return null;
        }

        var chat = await QueryWithIncludes()
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                item => item.Id == chatId
                    && (item.BuyerId == userId || item.SellerId == userId)
                    && !item.Listing.IsDeleted,
                cancellationToken);

        return chat is null
            ? null
            : DtoMapper.ToChatThread(chat, userId, presence.IsOnline(CounterpartyId(chat, userId)));
    }

    private IQueryable<ChatEntity> QueryWithIncludes()
    {
        return db.Chats
            .Include(chat => chat.Listing)
            .ThenInclude(listing => listing.Images)
            .Include(chat => chat.Buyer)
            .Include(chat => chat.Seller)
            .Include(chat => chat.Messages);
    }

    private async Task DeleteChatsForDeletedListingsAsync(Guid userId, CancellationToken cancellationToken)
    {
        await db.Chats
            .Where(chat => (chat.BuyerId == userId || chat.SellerId == userId)
                && db.Listings.Any(listing => listing.Id == chat.ListingId && listing.IsDeleted))
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<bool> DeleteChatForDeletedListingAsync(Guid chatId, Guid userId, CancellationToken cancellationToken)
    {
        var deleted = await db.Chats
            .Where(chat => chat.Id == chatId
                && (chat.BuyerId == userId || chat.SellerId == userId)
                && db.Listings.Any(listing => listing.Id == chat.ListingId && listing.IsDeleted))
            .ExecuteDeleteAsync(cancellationToken);

        return deleted > 0;
    }

    private static Guid CounterpartyId(ChatEntity chat, Guid userId)
    {
        return userId == chat.SellerId ? chat.BuyerId : chat.SellerId;
    }

    private static void MarkIncomingMessagesAsRead(ChatEntity chat, Guid userId)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var message in chat.Messages.Where(message => message.SenderId != userId && message.ReadAt is null))
        {
            message.ReadAt = now;
        }
    }
}

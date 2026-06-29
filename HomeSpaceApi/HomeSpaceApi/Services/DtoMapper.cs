using HomeSpaceApi.Data.Entities;
using HomeSpaceApi.Models;

namespace HomeSpaceApi.Services;

public static class DtoMapper
{
    public static UserProfile ToProfile(UserEntity user, int favoriteCount, int activeChats)
    {
        return new UserProfile(
            user.Id.ToString(),
            user.FullName,
            user.City,
            user.Phone,
            user.Email,
            user.AvatarUrl,
            SavedSearches: 0,
            favoriteCount,
            activeChats);
    }

    public static ListingDto ToListingDto(ListingEntity listing, Guid? currentUserId, bool ownerIsOnline)
    {
        var orderedImages = listing.Images
            .OrderBy(image => image.SortOrder)
            .Select(image => image.ImageUrl)
            .ToArray();

        return new ListingDto(
            listing.Id.ToString(),
            listing.OwnerId.ToString(),
            listing.DealType,
            listing.ObjectType,
            listing.Title,
            listing.City,
            listing.Address,
            listing.District,
            listing.MetroStation,
            listing.MetroMinutes,
            listing.Price,
            listing.Rooms,
            listing.Area,
            listing.Floor,
            listing.TotalFloors,
            listing.YearBuilt,
            listing.Description,
            listing.PublishedAt,
            listing.IsVerified,
            currentUserId is not null && listing.Favorites.Any(favorite => favorite.UserId == currentUserId),
            orderedImages.FirstOrDefault() ?? "",
            orderedImages,
            new LocationPoint(listing.Latitude, listing.Longitude, listing.Address),
            ToAgent(listing.Owner, ownerIsOnline),
            listing.Amenities.OrderBy(amenity => amenity.Name).Select(amenity => amenity.Name).ToArray());
    }

    public static ChatThread ToChatThread(ChatEntity chat, Guid currentUserId, bool counterpartyIsOnline)
    {
        var counterparty = currentUserId == chat.SellerId ? chat.Buyer : chat.Seller;
        var listingImages = chat.Listing.Images
            .OrderBy(image => image.SortOrder)
            .Select(image => image.ImageUrl)
            .ToArray();
        var messages = chat.Messages
            .OrderBy(message => message.SentAt)
            .Select(message => new ChatMessage(
                message.Id.ToString(),
                message.SenderId.ToString(),
                message.Text,
                message.SentAt,
                message.SenderId == currentUserId))
            .ToArray();
        var lastMessage = messages.LastOrDefault();

        return new ChatThread(
            chat.Id.ToString(),
            chat.ListingId.ToString(),
            chat.BuyerId.ToString(),
            chat.SellerId.ToString(),
            counterparty.FullName,
            counterparty.AvatarUrl,
            counterpartyIsOnline,
            chat.Listing.Title,
            new ChatListingPreview(
                chat.Listing.Id.ToString(),
                chat.Listing.Title,
                chat.Listing.Price,
                listingImages.FirstOrDefault() ?? "",
                chat.Listing.Address),
            lastMessage?.Text ?? "",
            lastMessage?.SentAt ?? chat.LastMessageAt,
            chat.Messages.Count(message => message.SenderId != currentUserId && message.ReadAt is null),
            messages);
    }

    private static Agent ToAgent(UserEntity user, bool isOnline)
    {
        return new Agent(
            user.Id.ToString(),
            user.FullName,
            user.Id == Data.DataSeeder.DemoUserId ? "Собственник" : "Агент",
            user.Id == Data.DataSeeder.ElenaId ? 4.9 : user.Id == Data.DataSeeder.MikhailId ? 4.7 : 4.8,
            user.Id == Data.DataSeeder.ElenaId ? 68 : user.Id == Data.DataSeeder.MikhailId ? 31 : 42,
            user.AvatarUrl,
            isOnline);
    }
}

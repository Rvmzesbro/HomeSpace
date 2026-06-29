using System.ComponentModel.DataAnnotations;

namespace HomeSpaceApi.Models;

public sealed class RegisterRequest
{
    [Required]
    [MinLength(2)]
    [MaxLength(160)]
    public string FullName { get; init; } = "";

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = "";

    [Required]
    [MinLength(6)]
    [MaxLength(128)]
    public string Password { get; init; } = "";

    [MaxLength(64)]
    public string? Phone { get; init; }

    [MaxLength(120)]
    public string? City { get; init; }
}

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = "";

    [Required]
    [MinLength(6)]
    [MaxLength(128)]
    public string Password { get; init; } = "";
}

public sealed record AuthResponse(string AccessToken, UserProfile User);

public sealed record UploadResponse(string Url);

public sealed class AssistantChatRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(2000)]
    public string Message { get; init; } = "";

    public IReadOnlyList<AssistantChatMessage>? History { get; init; }
}

public sealed record AssistantChatMessage(string Role, string Content);

public sealed record AssistantListingPreview(
    string Id,
    string Title,
    decimal Price,
    string CoverImageUrl,
    string Address,
    string DealType,
    int Rooms,
    decimal Area,
    int Floor,
    int TotalFloors,
    string MetroStation,
    int MetroMinutes);

public sealed record AssistantChatMessageDto(
    string Id,
    string Role,
    string Content,
    DateTimeOffset SentAt,
    IReadOnlyList<AssistantListingPreview> Listings);

public sealed record AssistantChatResponse(AssistantChatMessageDto Message, string Model);

public sealed class ProfileUpdateRequest
{
    [Required]
    [MinLength(2)]
    [MaxLength(160)]
    public string FullName { get; init; } = "";

    [Required]
    [MaxLength(120)]
    public string City { get; init; } = "";

    [MaxLength(64)]
    public string Phone { get; init; } = "";

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = "";

    public string? AvatarUrl { get; init; }
}

public sealed record UserProfile(
    string Id,
    string FullName,
    string City,
    string Phone,
    string Email,
    string AvatarUrl,
    int SavedSearches,
    int FavoriteCount,
    int ActiveChats);

public sealed class ListingUpsertRequest
{
    [Required]
    [MaxLength(32)]
    public string DealType { get; init; } = "";

    [Required]
    [MaxLength(32)]
    public string ObjectType { get; init; } = "";

    [Required]
    [MinLength(4)]
    [MaxLength(220)]
    public string Title { get; init; } = "";

    [Required]
    [MaxLength(120)]
    public string City { get; init; } = "";

    [Required]
    [MaxLength(255)]
    public string Address { get; init; } = "";

    [Required]
    [MaxLength(120)]
    public string District { get; init; } = "";

    [Required]
    [MaxLength(120)]
    public string MetroStation { get; init; } = "";

    [Range(0, 180)]
    public int MetroMinutes { get; init; }

    [Range(1, 999_999_999)]
    public decimal Price { get; init; }

    [Range(1, 20)]
    public int Rooms { get; init; }

    [Range(1, 10_000)]
    public decimal Area { get; init; }

    [Range(1, 200)]
    public int Floor { get; init; }

    [Range(1, 200)]
    public int TotalFloors { get; init; }

    [Range(1800, 2100)]
    public int YearBuilt { get; init; }

    [Required]
    [MinLength(20)]
    [MaxLength(4000)]
    public string Description { get; init; } = "";

    [Range(-90, 90)]
    public decimal Latitude { get; init; }

    [Range(-180, 180)]
    public decimal Longitude { get; init; }

    public IReadOnlyList<string>? ImageUrls { get; init; }

    public IReadOnlyList<string>? Amenities { get; init; }
}

public sealed record ListingQuery(
    string? Query,
    string? DealType,
    string? ObjectType,
    int? Rooms,
    decimal? MinPrice,
    decimal? MaxPrice,
    decimal? MinArea,
    decimal? MaxArea,
    int? MinFloor,
    int? MaxFloor,
    string? SortBy);

public sealed record ListingDto(
    string Id,
    string OwnerId,
    string DealType,
    string ObjectType,
    string Title,
    string City,
    string Address,
    string District,
    string MetroStation,
    int MetroMinutes,
    decimal Price,
    int Rooms,
    decimal Area,
    int Floor,
    int TotalFloors,
    int YearBuilt,
    string Description,
    DateTimeOffset PublishedAt,
    bool IsVerified,
    bool IsFavorite,
    string CoverImageUrl,
    IReadOnlyList<string> GalleryImageUrls,
    LocationPoint Location,
    Agent Agent,
    IReadOnlyList<string> Amenities);

public sealed record LocationPoint(decimal Latitude, decimal Longitude, string Address);

public sealed record Agent(
    string Id,
    string Name,
    string Role,
    double Rating,
    int ReviewCount,
    string AvatarUrl,
    bool IsOnline);

public sealed class CreateChatRequest
{
    [Required]
    public string ListingId { get; init; } = "";
}

public sealed class NewChatMessageRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(2000)]
    public string Text { get; init; } = "";
}

public sealed record ChatThread(
    string Id,
    string ListingId,
    string BuyerId,
    string SellerId,
    string AgentName,
    string AgentAvatarUrl,
    bool AgentOnline,
    string PropertyTitle,
    ChatListingPreview Listing,
    string LastMessage,
    DateTimeOffset LastMessageAt,
    int UnreadCount,
    IReadOnlyList<ChatMessage> Messages);

public sealed record ChatListingPreview(
    string Id,
    string Title,
    decimal Price,
    string CoverImageUrl,
    string Address);

public sealed record ChatMessage(
    string Id,
    string SenderId,
    string Text,
    DateTimeOffset SentAt,
    bool IsMine);

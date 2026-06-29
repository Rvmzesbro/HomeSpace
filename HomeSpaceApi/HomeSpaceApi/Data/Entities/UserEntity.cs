namespace HomeSpaceApi.Data.Entities;

public sealed class UserEntity
{
    public Guid Id { get; set; }

    public string FullName { get; set; } = "";

    public string Email { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    public string Phone { get; set; } = "";

    public string City { get; set; } = "Москва";

    public string AvatarUrl { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<ListingEntity> Listings { get; set; } = [];

    public ICollection<FavoriteEntity> Favorites { get; set; } = [];

    public ICollection<ChatEntity> BuyerChats { get; set; } = [];

    public ICollection<ChatEntity> SellerChats { get; set; } = [];

    public ICollection<MessageEntity> Messages { get; set; } = [];

    public ICollection<AssistantMessageEntity> AssistantMessages { get; set; } = [];
}

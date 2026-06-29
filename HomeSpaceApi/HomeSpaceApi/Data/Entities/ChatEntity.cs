namespace HomeSpaceApi.Data.Entities;

public sealed class ChatEntity
{
    public Guid Id { get; set; }

    public Guid ListingId { get; set; }

    public ListingEntity Listing { get; set; } = null!;

    public Guid BuyerId { get; set; }

    public UserEntity Buyer { get; set; } = null!;

    public Guid SellerId { get; set; }

    public UserEntity Seller { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset LastMessageAt { get; set; }

    public ICollection<MessageEntity> Messages { get; set; } = [];
}

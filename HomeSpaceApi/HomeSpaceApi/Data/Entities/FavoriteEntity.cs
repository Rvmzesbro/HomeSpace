namespace HomeSpaceApi.Data.Entities;

public sealed class FavoriteEntity
{
    public Guid UserId { get; set; }

    public UserEntity User { get; set; } = null!;

    public Guid ListingId { get; set; }

    public ListingEntity Listing { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }
}

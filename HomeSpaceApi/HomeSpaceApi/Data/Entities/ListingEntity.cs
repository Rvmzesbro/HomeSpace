namespace HomeSpaceApi.Data.Entities;

public sealed class ListingEntity
{
    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }

    public UserEntity Owner { get; set; } = null!;

    public string DealType { get; set; } = "";

    public string ObjectType { get; set; } = "";

    public string Title { get; set; } = "";

    public string City { get; set; } = "";

    public string Address { get; set; } = "";

    public string District { get; set; } = "";

    public string MetroStation { get; set; } = "";

    public int MetroMinutes { get; set; }

    public decimal Price { get; set; }

    public int Rooms { get; set; }

    public decimal Area { get; set; }

    public int Floor { get; set; }

    public int TotalFloors { get; set; }

    public int YearBuilt { get; set; }

    public string Description { get; set; } = "";

    public decimal Latitude { get; set; }

    public decimal Longitude { get; set; }

    public bool IsVerified { get; set; }

    public bool IsDeleted { get; set; }

    public DateTimeOffset PublishedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<ListingImageEntity> Images { get; set; } = [];

    public ICollection<ListingAmenityEntity> Amenities { get; set; } = [];

    public ICollection<FavoriteEntity> Favorites { get; set; } = [];

    public ICollection<ChatEntity> Chats { get; set; } = [];
}

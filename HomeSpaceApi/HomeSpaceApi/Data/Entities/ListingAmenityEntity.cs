namespace HomeSpaceApi.Data.Entities;

public sealed class ListingAmenityEntity
{
    public Guid Id { get; set; }

    public Guid ListingId { get; set; }

    public ListingEntity Listing { get; set; } = null!;

    public string Name { get; set; } = "";
}

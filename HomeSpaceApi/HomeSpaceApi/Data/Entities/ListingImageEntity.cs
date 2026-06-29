namespace HomeSpaceApi.Data.Entities;

public sealed class ListingImageEntity
{
    public Guid Id { get; set; }

    public Guid ListingId { get; set; }

    public ListingEntity Listing { get; set; } = null!;

    public string ImageUrl { get; set; } = "";

    public int SortOrder { get; set; }
}

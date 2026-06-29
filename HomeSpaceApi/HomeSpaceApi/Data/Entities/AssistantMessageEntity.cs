namespace HomeSpaceApi.Data.Entities;

public sealed class AssistantMessageEntity
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public UserEntity User { get; set; } = null!;

    public string Role { get; set; } = "";

    public string Content { get; set; } = "";

    public string ListingIds { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}

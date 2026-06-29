namespace HomeSpaceApi.Data.Entities;

public sealed class MessageEntity
{
    public Guid Id { get; set; }

    public Guid ChatId { get; set; }

    public ChatEntity Chat { get; set; } = null!;

    public Guid SenderId { get; set; }

    public UserEntity Sender { get; set; } = null!;

    public string Text { get; set; } = "";

    public DateTimeOffset SentAt { get; set; }

    public DateTimeOffset? ReadAt { get; set; }
}

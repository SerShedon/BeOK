namespace BeOk.Energy.Api.Domain;

public sealed class ActionFeedback
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public required string ActionKey { get; set; }
    public required string Rating { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

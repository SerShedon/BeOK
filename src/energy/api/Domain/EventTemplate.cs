namespace BeOk.Energy.Api.Domain;

public sealed class EventTemplate
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid OwnerId { get; set; }
    public required string Kind { get; set; }
    public required string Type { get; set; }
    public required string Context { get; set; }
    public int Impact { get; set; }
    public int? Effort { get; set; }
}

namespace BeOk.Energy.Api.Domain;

public sealed class Assessment
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required int[] Factors { get; set; }
    public required int[] Zones { get; set; }
    public int Version { get; set; } = 1;
}

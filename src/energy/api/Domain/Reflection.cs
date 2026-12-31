namespace BeOk.Energy.Api.Domain;

public sealed class Reflection
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid OwnerId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string Moment { get; set; } = "";
    public string Wish { get; set; } = "";
    public string Step { get; set; } = "";
    public string Notes { get; set; } = "";
    public int? Interest { get; set; }
    public int? Meaning { get; set; }
    public int? Energy { get; set; }
}

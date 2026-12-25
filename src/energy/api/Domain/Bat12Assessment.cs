namespace BeOk.Energy.Api.Domain;

public sealed class Bat12Assessment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid OwnerId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public required int[] Answers { get; set; }

    public BatResult Result(Bat12Assessment? previous = null)
    {
        var total = Mean(Answers);
        var scales = Answers.Chunk(3).Select(Mean).ToArray();
        var change = previous is null ? null : new BatChange(
            previous.CreatedAt,
            total - Mean(previous.Answers),
            scales.Zip(previous.Answers.Chunk(3), (value, prior) => value - Mean(prior)).ToArray());

        return new BatResult(Id, CreatedAt, total, scales, change);
    }

    private static decimal Mean(int[] values) =>
        Math.Round(values.Sum() / (decimal)values.Length, 2, MidpointRounding.AwayFromZero);
}

public record BatChange(DateTimeOffset PreviousAt, decimal Total, decimal[] Scales);
public record BatResult(Guid Id, DateTimeOffset CreatedAt, decimal Total, decimal[] Scales, BatChange? Change);

namespace BeOk.Energy.Api.Domain;

public sealed class Bat12Assessment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid OwnerId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public required int[] Answers { get; set; }

    public object Result()
    {
        static decimal Mean(int[] values) =>
            Math.Round(values.Sum() / (decimal)values.Length, 2, MidpointRounding.AwayFromZero);

        return new { Id, CreatedAt, Total = Mean(Answers), Scales = Answers.Chunk(3).Select(Mean).ToArray() };
    }
}

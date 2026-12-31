namespace BeOk.Energy.Api.Domain;

public sealed class PersonalQuest
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid OwnerId { get; set; }
    public string Title { get; set; } = "";
    public string Gift { get; set; } = "";
    public int Period { get; set; }
    public DateOnly Due { get; set; }
    public bool Pinned { get; set; }
    public int RepeatMask { get; set; }
    public Guid? PlanId { get; set; }
    public string? StepKey { get; set; }
    public Guid? PreviousId { get; set; }
    public string? Rating { get; set; }
    public Guid? SourceId { get; set; }
    public DateOnly? Occurrence { get; set; }
    public bool Cancelled { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateOnly? CompletedDay { get; set; }
    public DateTimeOffset? ReceivedAt { get; set; }
    public DateOnly? Reminder { get; set; }
    public string Zone { get; set; } = "UTC";
    public int Reward => Progression.Rewards[Period];
}

public static class Progression
{
    public static readonly int[] Rewards = [10, 30, 80, 200];
    public static readonly int[] Thresholds = [0, 0, 20, 60, 120, 200, 300, 450, 600, 800, 1000, 1300, 1600, 2000, 2500];
    public static readonly int[] PeriodLevels = [3, 7, 12, 15];

    public static int Level(int total, bool assessed, int previous) =>
        Math.Max(previous, total == 0 && !assessed ? 1 : Array.FindLastIndex(Thresholds, n => total >= n) + 1);
}

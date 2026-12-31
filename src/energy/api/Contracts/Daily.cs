namespace BeOk.Energy.Api.Contracts;

public sealed record DayInput(DateOnly Day, int Revision, int? Mood, int? Energy,
    int? Sleep, bool SleepPlus, int? Screen, bool ScreenPlus, int? Steps, bool StepsPlus, int Goal,
    bool? Rest, bool? Alcohol, bool? Walk, bool? Stretch, bool Workout, bool Music, bool Talk, bool RenewWalk);

public sealed record DayEntry(DateOnly Day, int Revision, int? Mood, int? Energy,
    int? Sleep, bool SleepPlus, int? Screen, bool ScreenPlus, int? Steps, bool StepsPlus, int Goal,
    bool? Rest, bool? Alcohol, bool? Walk, bool? Stretch, bool Workout, bool Music, bool Talk, DateTimeOffset UpdatedAt, DateTimeOffset? MoodAt,
    DateTimeOffset? EnergyAt, DateTimeOffset? WalkAt, int Experience);

public sealed record PastDay(DateOnly Day, int? Mood, int? Energy, int Experience, int? Sleep,
    bool SleepPlus, int? Screen, bool ScreenPlus, int? Steps, bool StepsPlus);

public sealed record EffectDay(DateOnly Day, string[]? Effects);

public sealed record DaySnapshot(DateOnly Day, DayEntry? Current, bool Yesterday,
    string[] Effects, bool? RecentWalk, IEnumerable<PastDay> History, ProgressView Progress, EffectDay[] EffectWeek);

public sealed record QuestCommand(DateOnly Day, int Revision, string Action, Guid? Id,
    string? Title, string? Gift, int Period, DateOnly? Due, DateOnly? Reminder, int RepeatMask,
    Guid? PlanId, string? StepKey, Guid? PreviousId, string? Rating);

public sealed record QuestView(Guid Id, string Title, string Gift, int Period, DateOnly Due,
    bool Pinned, int RepeatMask, bool Cancelled, DateTimeOffset? CompletedAt,
    DateTimeOffset? ReceivedAt, DateOnly? Reminder, DateOnly? CompletedDay, int Reward,
    Guid? SourceId, DateOnly? Occurrence, Guid? PlanId, string? StepKey, Guid? PreviousId, string? Rating);

public sealed record ProgressView(int Revision, int Level, int Today, int Total, int Week,
    int[] Thresholds, int[] Rewards, int[] PeriodLevels, SavedSections Saved, QuestView[] Quests, bool PersonalYesterday, bool DailyYesterday, int RestDays);

public sealed record SavedSections(bool Diary, bool Plans, bool Weekly, bool Bat, bool CheckIns);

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

public sealed record DaySnapshot(DateOnly Day, DayEntry? Current, bool Yesterday,
    string[] Effects, bool? RecentWalk, IEnumerable<PastDay> History);

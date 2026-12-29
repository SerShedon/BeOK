namespace BeOk.Energy.Api.Domain;

public sealed class DailyState
{
    public Guid OwnerId { get; set; }
    public DateOnly Day { get; set; }
    public required string Zone { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? MoodAt { get; private set; }
    public DateTimeOffset? EnergyAt { get; private set; }

    public void UpdateRatings(int? mood, int? energy, DateTimeOffset now)
    {
        if (Mood != mood)
        {
            MoodAt = mood.HasValue ? now : null;
            Mood = mood;
        }

        if (Energy != energy)
        {
            EnergyAt = energy.HasValue ? now : null;
            Energy = energy;
        }
    }

    public int Revision { get; set; }
    public int? Mood { get; set; }
    public int? Energy { get; set; }
    public int? Sleep { get; set; }
    public bool SleepPlus { get; set; }
    public int? Screen { get; set; }
    public bool ScreenPlus { get; set; }
    public int? Steps { get; set; }
    public bool StepsPlus { get; set; }
    public int Goal { get; set; }
    public bool? Rest { get; set; }
    public bool? Alcohol { get; set; }
    public bool? Walk { get; set; }
    public DateTimeOffset? WalkAt { get; set; }
    public bool? Stretch { get; set; }
    public bool Workout { get; set; }
    public bool Music { get; set; }
    public bool Talk { get; set; }

    public bool? RecentWalk(DateTimeOffset now) => WalkAt?.AddHours(4) > now ? Walk : null;

    public int Experience => 10 * new[] { Walk == true, Stretch == true, Steps >= Goal, Workout, Music, Talk }.Count(x => x);

    public IEnumerable<string> Effects(DateTimeOffset now, bool yesterday)
    {
        if (Screen > 120)
        {
            yield return "screen";
        }

        if (Alcohol == true || yesterday)
        {
            yield return "alcohol";
        }

        if (Rest.HasValue)
        {
            yield return Rest.Value ? "rest" : "tired";
        }

        if (RecentWalk(now) is bool walked)
        {
            yield return walked ? "walk" : "indoors";
        }

        if (Stretch.HasValue)
        {
            yield return Stretch.Value ? "stretch" : "stiff";
        }

        if (Steps >= Goal)
        {
            yield return "steps";
        }

        if (Workout)
        {
            yield return "workout";
        }

        if (Music)
        {
            yield return "music";
        }

        if (Talk)
        {
            yield return "talk";
        }
    }
}

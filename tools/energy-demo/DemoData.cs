using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;

internal static class DemoData
{
    public static readonly string[] Profiles = ["empty", "unlocked", "start", "month", "busy", "recovery", "edge"];
    private static readonly string[] Drainers = ["Встречи подряд", "Срочная задача", "Долгая дорога"];
    private static readonly string[] Restorers = ["Прогулка", "Чтение", "Пауза без экрана"];

    public static async Task SeedAsync(BeOkDbContext db, DateTimeOffset now)
    {
        foreach (var profile in Profiles)
        {
            var owner = Guid.CreateVersion7();
            db.Users.Add(new User
            {
                Id = owner,
                ExternalId = profile,
                Username = profile,
                HighestLevel = profile == "empty" ? 1 : 15,
                CreatedAt = now.AddDays(-30),
            });
            if (profile is "empty" or "unlocked")
            {
                continue;
            }

            if (profile == "start")
            {
                for (var offset = 1; offset <= 3; offset++)
                {
                    var at = now.AddDays(-offset);
                    db.Add(new DailyState
                    {
                        OwnerId = owner,
                        Day = DateOnly.FromDateTime(at.UtcDateTime),
                        Zone = "UTC",
                        UpdatedAt = at,
                        Revision = 1,
                        Goal = 7000,
                        Steps = offset == 1 ? 8500 : 3200,
                        Workout = offset == 2,
                        Screen = offset == 1 ? 135 : 60,
                        Rest = offset != 2
                    });
                }
            }

            if (profile == "month")
            {
                int[] mood = [3, 4, 5, 4, 2, 3, 2, 4, 3, 5];
                int[] energy = [4, 2, 3, 5, 3, 4, 2, 3, 3, 4, 5];
                for (var offset = 1; offset < 30; offset++)
                {
                    if (offset == 12)
                    {
                        continue;
                    }

                    var at = now.AddDays(-offset);
                    var state = new DailyState
                    {
                        OwnerId = owner,
                        Day = DateOnly.FromDateTime(at.UtcDateTime),
                        Zone = "UTC",
                        UpdatedAt = at,
                        Revision = 1,
                        Goal = 7000
                    };
                    state.UpdateRatings(mood[offset % mood.Length], energy[offset % energy.Length], at);
                    db.Add(state);
                }

                db.AddRange(
                    new Bat12Assessment { OwnerId = owner, CreatedAt = now.AddDays(-28), Answers = [4, 4, 4, 3, 3, 3, 2, 2, 2, 3, 3, 3] },
                    new Bat12Assessment { OwnerId = owner, CreatedAt = now.AddDays(-14), Answers = [3, 3, 3, 3, 3, 3, 3, 3, 3, 2, 2, 2] },
                    new Bat12Assessment { OwnerId = owner, CreatedAt = now, Answers = [2, 2, 2, 3, 3, 3, 4, 4, 4, 1, 1, 1] });
            }

            var days = profile switch { "start" => 3, "month" or "edge" => 30, _ => 14 };
            var count = profile == "edge" ? 12 : 3;
            for (var day = 0; day < days; day++)
            {
                if (profile == "edge" && day % 4 == 1)
                {
                    continue;
                }

                for (var slot = 0; slot < count; slot++)
                {
                    var restores = profile switch
                    {
                        "busy" => slot == 0 && day % 2 == 0,
                        "recovery" => day < 7 ? slot != 2 : slot == 0,
                        _ => (day + slot) % 2 == 0,
                    };
                    var extreme = profile == "edge" && slot == 0;
                    var names = restores ? Restorers : Drainers;
                    db.EnergyEvents.Add(new EnergyEvent
                    {
                        Id = Guid.CreateVersion7(),
                        OwnerId = owner,
                        Kind = restores ? EnergyEventKind.Restorer : EnergyEventKind.Drainer,
                        Type = extreme ? new string('Я', 500) : names[(day + slot) % names.Length],
                        Context = extreme ? new string('Д', 500) : slot % 2 == 0 ? "После обеда" : "Между встречами",
                        Impact = extreme ? 1 : restores || profile == "busy" ? 5 : 3,
                        MoodImpact = profile == "month" ? restores ? 1 + slot % 2 : -1 - slot % 2 : null,
                        Effort = restores ? 1 + day % 3 : null,
                        CreatedAt = now.AddDays(-day).AddMinutes(-slot * 35),
                    });
                }
            }

            if (profile != "start")
            {
                AddPlan(db, owner, profile, now);
            }
        }
        await db.SaveChangesAsync();
    }

    private static void AddPlan(BeOkDbContext db, Guid owner, string profile, DateTimeOffset now)
    {
        var data = RecoveryPlanFactory.Create("Оставить силы на вечер", 14,
            "Три вечера в неделю заканчивать работу вовремя",
            ["Одна важная задача до обеда", "Перерыв между встречами"],
            ["Пройтись после обеда", "Десять минут без телефона"]).Plan!;
        var plan = new RecoveryPlan
        {
            Id = Guid.CreateVersion7(),
            OwnerId = owner,
            GoalText = data.GoalText,
            HorizonDays = data.HorizonDays,
            CriteriaText = data.CriteriaText,
            Priorities = data.Priorities.ToList(),
            Practices = data.Practices.ToList(),
            LoadScore = data.LoadScore,
            IsActive = true,
            CreatedAt = now.AddDays(-13).AddMinutes(-1),
        };
        db.RecoveryPlans.Add(plan);
        for (var day = profile == "month" ? 1 : 0; day < 14; day++)
        {
            var energy = profile switch
            {
                "busy" => 2,
                "recovery" => 5 - day / 4,
                _ => 3,
            };
            db.RecoveryCheckIns.Add(new RecoveryCheckIn
            {
                Id = Guid.CreateVersion7(),
                OwnerId = owner,
                RecoveryPlanId = plan.Id,
                CreatedAt = now.AddDays(-day),
                Energy = energy,
                Stress = 6 - energy,
                Progress = energy <= 2 ? RecoveryProgress.Partial : RecoveryProgress.OnTrack,
                Overload = energy <= 2,
            });
        }
    }
}

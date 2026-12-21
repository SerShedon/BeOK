using BeOk.Energy.Api.Domain;

namespace BeOk.Energy.Api.Tests;

public sealed class EnergyInsightsDomainTests
{
    [Fact]
    public void Period_window_covers_today_and_the_previous_six_days()
    {
        var reference = new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);

        var window = PeriodWindow.For(reference);

        window.StartAt.Should().Be(new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero));
        window.EndAt.Should().Be(new DateTimeOffset(2026, 11, 23, 23, 59, 59, 999, TimeSpan.Zero).AddTicks(9999));
        window.Contains(new DateTimeOffset(2026, 11, 17, 12, 0, 0, TimeSpan.Zero)).Should().BeTrue();
        window.Contains(new DateTimeOffset(2026, 11, 16, 23, 59, 0, TimeSpan.Zero)).Should().BeFalse();
        window.Contains(new DateTimeOffset(2026, 11, 24, 0, 0, 0, TimeSpan.Zero)).Should().BeFalse();
    }

    [Fact]
    public void Patterns_are_ranked_by_frequency_and_average_impact()
    {
        var events = new[]
        {
            CreateEvent("drainer", "Почта", 5),
            CreateEvent("drainer", "почта", 4),
            CreateEvent("drainer", "Сложная задача", 4),
        };

        var patterns = EnergyTypeAggregator.Aggregate(events, EnergyEventKind.Drainer);

        patterns.Should().HaveCount(2);
        patterns[0].Count.Should().Be(2);
        patterns[0].AverageImpact.Should().Be(4.5);
        patterns[1].Type.Should().Be("Сложная задача");
    }

    [Fact]
    public void Grouping_is_case_insensitive_and_trims_display_type()
    {
        var events = new[]
        {
            CreateEvent("drainer", "  Почта  ", 5),
            CreateEvent("drainer", "почта", 4),
        };

        var patterns = EnergyTypeAggregator.Aggregate(events, EnergyEventKind.Drainer);

        patterns.Should().ContainSingle();
        patterns[0].Count.Should().Be(2);
        patterns[0].Type.Should().Be("Почта");
    }

    [Fact]
    public void Quick_wins_are_high_impact_low_effort_restorers()
    {
        var events = new[]
        {
            CreateEvent("restorer", "Прогулка", 5, effort: 1),
            CreateEvent("restorer", "Прогулка", 4, effort: 2),
            CreateEvent("restorer", "Музыка", 3, effort: 3),
        };

        var restorers = EnergyTypeAggregator.Aggregate(events, EnergyEventKind.Restorer);
        var quickWins = EnergyActionsBuilder.SelectQuickWins(restorers);

        quickWins.Should().ContainSingle(item => item.Type == "Прогулка");
    }

    [Fact]
    public void High_impact_low_effort_restorers_become_prioritized_actions()
    {
        var events = new[]
        {
            CreateEvent("restorer", "Прогулка", 5, effort: 1),
            CreateEvent("restorer", "Прогулка", 4, effort: 2),
            CreateEvent("drainer", "Совещания", 4),
        };

        var restorers = EnergyTypeAggregator.Aggregate(events, EnergyEventKind.Restorer);
        var drainers = EnergyTypeAggregator.Aggregate(events, EnergyEventKind.Drainer);
        var actions = EnergyActionsBuilder.Build(drainers, restorers);

        actions[0].Title.Should().Contain("Прогулка");
        actions[0].Effect.Should().Be("Высокий эффект");
        actions[0].Difficulty.Should().Be("Низкая сложность");
        actions.Should().OnlyContain(action => !string.IsNullOrEmpty(action.Effect) && !string.IsNullOrEmpty(action.Difficulty));
    }

    [Fact]
    public void Weekly_actions_are_limited_to_three()
    {
        var drainers = EnergyTypeAggregator.Aggregate(
            new[]
            {
                CreateEvent("drainer", "Совещания", 4),
                CreateEvent("drainer", "Совещания", 5),
                CreateEvent("drainer", "Почта", 3),
            },
            EnergyEventKind.Drainer);
        var restorers = EnergyTypeAggregator.Aggregate(
            new[] { CreateEvent("restorer", "Прогулка", 4, effort: 2) },
            EnergyEventKind.Restorer);

        var actions = EnergyActionsBuilder.Build(drainers, restorers);

        actions.Should().HaveCountGreaterThanOrEqualTo(1).And.HaveCountLessThanOrEqualTo(3);
    }

    private static EnergyEvent CreateEvent(
        string kind,
        string type,
        int impact,
        int? effort = null)
    {
        return new EnergyEvent
        {
            Id = Guid.NewGuid(),
            Kind = kind == "restorer" ? EnergyEventKind.Restorer : EnergyEventKind.Drainer,
            Type = type,
            Context = "Тестовый контекст",
            Impact = impact,
            Effort = kind == "restorer" ? effort ?? 2 : null,
            CreatedAt = new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.Zero),
        };
    }
}

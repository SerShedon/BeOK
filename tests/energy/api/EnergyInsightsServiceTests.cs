using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Tests;

public sealed class EnergyInsightsServiceTests
{
    private static readonly Guid OwnerId = Guid.CreateVersion7();
    private static readonly DateTimeOffset Reference = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Weekly_leaders_separate_frequency_from_strength_and_skip_missing_mood()
    {
        await using var db = CreateDbContext();
        var meeting = CreateEvent(EnergyEventKind.Drainer, "Встречи", 2, Reference);
        meeting.MoodImpact = -2;
        var trip = CreateEvent(EnergyEventKind.Drainer, "Дорога", 5, Reference);
        trip.MoodImpact = 0;
        var walk = CreateEvent(EnergyEventKind.Restorer, "Прогулка", 4, Reference);
        walk.MoodImpact = 2;
        db.AddRange(meeting, trip, walk, CreateEvent(EnergyEventKind.Drainer, "встречи", 3, Reference),
            CreateEvent(EnergyEventKind.Restorer, "Чтение", 4, Reference));
        await db.SaveChangesAsync();
        var service = new EnergyInsightsService(db, new FixedCurrentUser(OwnerId));
        var leaders = (await service.GetAsync(Reference, default)).Leaders!;
        leaders.StrongestLoss.Single().Type.Should().Be("Дорога");
        leaders.MostFrequentLoss.Single().Count.Should().Be(2);
        leaders.StrongestGain.Should().HaveCount(2);
        leaders.MoodLoss.Single().Average.Should().Be(-2);
        leaders.MoodLoss.Single().EventIds.Should().Equal(meeting.Id);
        leaders.MoodGain.Single().EventIds.Should().Equal(walk.Id);
    }

    [Fact]
    public async Task Factor_sources_match_the_group_owner_kind_and_week()
    {
        await using var db = CreateDbContext();
        var first = CreateEvent(EnergyEventKind.Restorer, "Парк", 4, Reference);
        var second = CreateEvent(EnergyEventKind.Restorer, " парк ", 3, Reference.AddDays(-6));
        var other = CreateEvent(EnergyEventKind.Restorer, "Парк", 5, Reference);
        other.OwnerId = Guid.CreateVersion7();
        db.EnergyEvents.AddRange(first, second, other,
            CreateEvent(EnergyEventKind.Restorer, "Парк", 4, Reference.AddDays(-7)),
            CreateEvent(EnergyEventKind.Drainer, "Парк", 2, Reference));
        await db.SaveChangesAsync();
        var service = new EnergyInsightsService(db, new FixedCurrentUser(OwnerId));
        var week = await service.GetAsync(Reference, CancellationToken.None);
        week.Restorers.Single().EventIds.Should().BeEquivalentTo(new[] { first.Id, second.Id });
    }

    [Fact]
    public async Task GetAsync_returns_null_average_for_empty_period()
    {
        await using var dbContext = CreateDbContext();
        var service = new EnergyInsightsService(dbContext, new FixedCurrentUser(OwnerId));

        var insights = await service.GetAsync(Reference, CancellationToken.None);

        insights.Summary.DrainerCount.Should().Be(0);
        insights.Summary.RestorerCount.Should().Be(0);
        insights.Summary.AverageImpact.Should().BeNull();
        insights.Comparison.DrainerChange.Should().BeNull();
        insights.Days.Should().HaveCount(7).And.OnlyContain(day => day.DrainerCount == 0 && day.RestorerCount == 0);
        insights.Drainers.Should().BeEmpty();
        insights.Restorers.Should().BeEmpty();
        insights.Actions.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_uses_only_events_inside_the_week_window()
    {
        await using var dbContext = CreateDbContext();
        dbContext.EnergyEvents.AddRange(
            CreateEvent(EnergyEventKind.Drainer, "Почта", 5, at: Reference.AddDays(0)),
            CreateEvent(EnergyEventKind.Drainer, "Почта", 4, at: Reference.AddDays(-1)),
            CreateEvent(EnergyEventKind.Drainer, "Вне периода", 3, at: Reference.AddDays(-10)));
        await dbContext.SaveChangesAsync();
        var service = new EnergyInsightsService(dbContext, new FixedCurrentUser(OwnerId));

        var insights = await service.GetAsync(Reference, CancellationToken.None);

        insights.Drainers.Should().ContainSingle();
        insights.Drainers[0].Type.Should().Be("Почта");
        insights.Drainers[0].Count.Should().Be(2);
        insights.Drainers[0].AverageImpact.Should().Be(4.5);
        insights.Comparison.PreviousPeriod.EndAt.AddTicks(1).Should().Be(insights.Period.StartAt);
        insights.Comparison.PreviousDrainerCount.Should().Be(1);
        insights.Comparison.DrainerChange.Should().Be(1);
        insights.Comparison.RestorerChange.Should().Be(0);
        insights.Summary.DrainerCount.Should().Be(2);
    }

    [Fact]
    public async Task GetAsync_computes_summary_and_period_window()
    {
        await using var dbContext = CreateDbContext();
        dbContext.EnergyEvents.AddRange(
            CreateEvent(EnergyEventKind.Drainer, "Почта", 5, at: Reference.AddDays(0)),
            CreateEvent(EnergyEventKind.Restorer, "Прогулка", 4, effort: 2, at: Reference.AddDays(-2)));
        await dbContext.SaveChangesAsync();
        var service = new EnergyInsightsService(dbContext, new FixedCurrentUser(OwnerId));

        var insights = await service.GetAsync(Reference, CancellationToken.None);

        insights.Period.StartAt.Should().Be(new DateTimeOffset(2026, 11, 18, 0, 0, 0, TimeSpan.Zero));
        insights.Summary.DrainerCount.Should().Be(1);
        insights.Summary.RestorerCount.Should().Be(1);
        insights.Summary.AverageImpact.Should().Be(4.5);
        insights.Comparison.RestorerChange.Should().BeNull();
        insights.Restorers.Should().ContainSingle();
        insights.QuickWins.Should().ContainSingle(item => item.Type == "Прогулка");
    }

    [Fact]
    public async Task Daily_counts_cover_only_the_owners_seven_utc_dates()
    {
        await using var db = CreateDbContext();
        var start = new DateTimeOffset(2025, 12, 29, 0, 0, 0, TimeSpan.Zero);
        var other = CreateEvent(EnergyEventKind.Drainer, "Другое", 5, start);
        other.OwnerId = Guid.CreateVersion7();
        db.EnergyEvents.AddRange(
            other,
            CreateEvent(EnergyEventKind.Drainer, "До", 5, start.AddTicks(-1)),
            CreateEvent(EnergyEventKind.Drainer, "Работа", 3, start),
            CreateEvent(EnergyEventKind.Restorer, "Пауза", 4, start.AddHours(23), 1),
            CreateEvent(EnergyEventKind.Restorer, "Прогулка", 5, start.AddDays(7).AddTicks(-1), 2),
            CreateEvent(EnergyEventKind.Restorer, "После", 4, start.AddDays(7), 1));
        await db.SaveChangesAsync();

        var service = new EnergyInsightsService(db, new FixedCurrentUser(OwnerId));
        var result = await service.GetAsync(start.AddDays(6), CancellationToken.None);

        result.Days.Select(day => day.Date).Should().Equal(
            Enumerable.Range(0, 7).Select(offset => new DateOnly(2025, 12, 29).AddDays(offset)));
        result.Days.Select(day => day.DrainerCount).Should().Equal(1, 0, 0, 0, 0, 0, 0);
        result.Days.Select(day => day.RestorerCount).Should().Equal(1, 0, 0, 0, 0, 0, 1);
        result.Summary.DrainerCount.Should().Be(1);
        result.Summary.RestorerCount.Should().Be(2);
    }

    [Fact]
    public async Task Repeated_hour_counts_twice_in_one_day_and_spring_still_has_seven_dates()
    {
        await using var db = CreateDbContext();
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var first = new DateTimeOffset(2026, 11, 1, 5, 30, 0, TimeSpan.Zero);
        db.EnergyEvents.AddRange(CreateEvent(EnergyEventKind.Drainer, "A", 3, first),
            CreateEvent(EnergyEventKind.Drainer, "B", 3, first.AddHours(1)));
        await db.SaveChangesAsync();
        var service = new EnergyInsightsService(db, new FixedCurrentUser(OwnerId));
        var fall = await service.GetAsync(first.AddHours(2), default, zone);
        fall.Days.Should().HaveCount(7);
        fall.Days.Last().DrainerCount.Should().Be(2);
        var spring = await service.GetAsync(new DateTimeOffset(2026, 3, 8, 12, 0, 0, TimeSpan.Zero), default, zone);
        spring.Days.Should().HaveCount(7);
        (spring.Period.EndAt.AddTicks(1) - spring.Period.StartAt).TotalHours.Should().Be(167);
    }

    [Fact]
    public async Task Legacy_utc_events_are_grouped_at_moscow_midnight_without_rewriting()
    {
        await using var db = CreateDbContext();
        var midnight = new DateTimeOffset(2026, 12, 20, 21, 0, 0, TimeSpan.Zero);
        db.EnergyEvents.AddRange(CreateEvent(EnergyEventKind.Drainer, "A", 3, midnight.AddMinutes(-1)),
            CreateEvent(EnergyEventKind.Drainer, "B", 3, midnight));
        await db.SaveChangesAsync();
        var service = new EnergyInsightsService(db, new FixedCurrentUser(OwnerId));
        var week = await service.GetAsync(midnight, default, TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow"));
        week.Days.TakeLast(2).Select(d => d.DrainerCount).Should().Equal(1, 1);
        week.Days.Last().Date.Should().Be(new DateOnly(2026, 12, 21));
        db.ChangeTracker.HasChanges().Should().BeFalse();
        db.EnergyEvents.AsNoTracking().ToList().Should().OnlyContain(x => x.TimeZoneId == null);
    }

    private static BeOkDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<BeOkDbContext>()
            .UseInMemoryDatabase($"energy-insights-{Guid.NewGuid()}")
            .Options;

        return new BeOkDbContext(options);
    }

    private static EnergyEvent CreateEvent(
        EnergyEventKind kind,
        string type,
        int impact,
        DateTimeOffset at,
        int? effort = null)
    {
        return new EnergyEvent
        {
            Id = Guid.CreateVersion7(),
            OwnerId = OwnerId,
            Kind = kind,
            Type = type,
            Context = "Тестовый контекст",
            Impact = impact,
            Effort = kind == EnergyEventKind.Restorer ? effort ?? 2 : null,
            CreatedAt = at,
        };
    }
}

using BeOk.Energy.Api.Domain;

namespace BeOk.Energy.Api.Tests;

public sealed class RecoveryDomainTests
{
    [Fact]
    public void Overscoped_goals_are_detected_with_a_suggestion()
    {
        var scope = GoalScopeAssessment.Assess(
            "Хочу полностью изменить все сразу и всегда быть в идеальной форме",
            "Делать много всего и также закрыть все зоны");

        scope.IsOverscoped.Should().BeTrue();
        scope.Reasons.Should().NotBeEmpty();
        scope.Suggestion.Should().Contain("Сузьте цель");
    }

    [Fact]
    public void Short_focused_goal_is_not_overscoped()
    {
        var scope = GoalScopeAssessment.Assess(
            "Снизить вечернее истощение",
            "4 из 7 дней заканчиваю работу без перегруза");

        scope.IsOverscoped.Should().BeFalse();
        scope.Suggestion.Should().BeEmpty();
    }

    [Fact]
    public void Create_builds_a_plan_with_server_load_score()
    {
        var result = RecoveryPlanFactory.Create(
            "Снизить вечернее истощение",
            7,
            "4 из 7 дней заканчиваю работу без перегруза",
            ["Одна ключевая задача"],
            ["10 минут прогулки"]);

        result.IsValid.Should().BeTrue();
        result.Plan.Should().NotBeNull();
        result.Plan!.GoalText.Should().Be("Снизить вечернее истощение");
        result.Plan.HorizonDays.Should().Be(7);
        result.Plan.LoadScore.Should().Be(3);
    }

    [Fact]
    public void Create_rejects_overscoped_goal()
    {
        var result = RecoveryPlanFactory.Create(
            "Полностью изменить все аспекты жизни сразу и всегда держать идеальный режим",
            7,
            "Сделать сразу много направлений",
            ["Одна ключевая задача"],
            ["10 минут прогулки"]);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainKey("goalScope");
    }

    [Fact]
    public void Create_limits_priorities_and_practices_to_three()
    {
        var result = RecoveryPlanFactory.Create(
            "Стабилизировать ритм",
            10,
            "5 из 7 рабочих дней с паузами",
            ["Фокус 1", "Фокус 2", "Фокус 3", "Фокус 4"],
            ["Практика 1", "Практика 2", "Практика 3", "Практика 4"]);

        result.Plan!.Priorities.Should().Equal("Фокус 1", "Фокус 2", "Фокус 3");
        result.Plan.Practices.Should().Equal("Практика 1", "Практика 2", "Практика 3");
        result.Plan.LoadScore.Should().Be(9);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(22)]
    public void Create_rejects_out_of_range_horizon(int horizon)
    {
        var result = RecoveryPlanFactory.Create(
            "Снизить перегруз",
            horizon,
            "4 из 7 дней без срыва",
            ["Приоритет 1"],
            ["Практика 1"]);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainKey("horizonDays");
    }

    [Theory]
    [InlineData(1, 3, RecoveryProgress.OnTrack, false, true)]
    [InlineData(3, 4, RecoveryProgress.OnTrack, false, true)]
    [InlineData(3, 3, RecoveryProgress.OffTrack, false, true)]
    [InlineData(3, 3, RecoveryProgress.Partial, true, true)]
    [InlineData(3, 3, RecoveryProgress.Partial, false, false)]
    public void Suggests_a_lighter_day(int energy, int stress, RecoveryProgress progress, bool overload, bool expected)
    {
        PlanLoadAdapter.SuggestSimplification(energy, stress, progress, overload).Should().Be(expected);
    }
}

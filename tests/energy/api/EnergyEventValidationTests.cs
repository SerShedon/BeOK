using BeOk.Energy.Api.Domain;

namespace BeOk.Energy.Api.Tests;

public sealed class EnergyEventValidationTests
{
    [Fact]
    public void Drainer_is_valid_without_effort()
    {
        var errors = EnergyEventValidation.Validate(new("drainer", "Встреча", "После обеда", 4, null));

        errors.Should().BeEmpty();
    }

    [Fact]
    public void Restorer_requires_effort()
    {
        var errors = EnergyEventValidation.Validate(new("restorer", "Прогулка", "После работы", 4, null));

        errors.Keys.Should().Contain("effort");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Impact_must_be_between_one_and_five(int impact)
    {
        var errors = EnergyEventValidation.Validate(new("drainer", "Встреча", "После обеда", impact, null));

        errors.Keys.Should().Contain("impact");
    }

    [Fact]
    public void Drainer_cannot_have_effort()
    {
        var errors = EnergyEventValidation.Validate(new("drainer", "Встреча", "После обеда", 4, 2));

        errors.Keys.Should().Contain("effort");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Restorer_effort_must_be_between_one_and_five(int effort)
    {
        var errors = EnergyEventValidation.Validate(new("restorer", "Прогулка", "После работы", 4, effort));

        errors.Keys.Should().Contain("effort");
    }

    [Fact]
    public void Required_text_must_not_be_blank()
    {
        var errors = EnergyEventValidation.Validate(new("drainer", " ", " ", 4, null));

        errors.Keys.Should().Contain("type").And.Contain("context");
    }

    [Fact]
    public void Kind_must_be_supported()
    {
        var errors = EnergyEventValidation.Validate(new("other", "Событие", "Контекст", 3, null));

        errors.Keys.Should().Contain("kind");
    }
}

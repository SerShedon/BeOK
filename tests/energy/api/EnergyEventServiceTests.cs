using BeOk.Energy.Api.Contracts.EnergyEvents;
using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Tests;

public sealed class EnergyEventServiceTests
{
    private static readonly Guid OwnerId = Guid.CreateVersion7();

    [Fact]
    public async Task CreateAsync_trims_text_sets_server_fields_and_persists_event()
    {
        await using var dbContext = CreateDbContext();
        var service = new EnergyEventService(dbContext, new FixedCurrentUser(OwnerId));
        var before = DateTimeOffset.UtcNow;

        var result = await service.CreateAsync(
            new CreateEnergyEventRequest("drainer", "  Созвон  ", "  После обеда  ", 4, null),
            CancellationToken.None);

        var persistedEvent = await dbContext.EnergyEvents.SingleAsync();
        result.IsValid.Should().BeTrue();
        result.Event.Should().NotBeNull();
        result.Event!.Id.Should().NotBe(Guid.Empty);
        result.Event.Kind.Should().Be("drainer");
        result.Event.Type.Should().Be("Созвон");
        result.Event.Context.Should().Be("После обеда");
        result.Event.Impact.Should().Be(4);
        result.Event.Effort.Should().BeNull();
        result.Event.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTimeOffset.UtcNow);
        persistedEvent.Kind.Should().Be(EnergyEventKind.Drainer);
        persistedEvent.Id.Should().Be(result.Event.Id);
        persistedEvent.OwnerId.Should().Be(OwnerId);
    }

    [Fact]
    public async Task CreateAsync_returns_validation_errors_without_persisting_invalid_event()
    {
        await using var dbContext = CreateDbContext();
        var service = new EnergyEventService(dbContext, new FixedCurrentUser(OwnerId));

        var result = await service.CreateAsync(
            new CreateEnergyEventRequest("drainer", "Встреча", "Работа", 4, 2),
            CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.Event.Should().BeNull();
        result.Errors.Should().ContainKey("effort");
        (await dbContext.EnergyEvents.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task GetAllAsync_returns_events_newest_first_and_maps_enum_to_api_values()
    {
        await using var dbContext = CreateDbContext();
        var olderEvent = CreateEntity(EnergyEventKind.Drainer, "Работа", DateTimeOffset.UtcNow.AddHours(-1));
        var newerEvent = CreateEntity(EnergyEventKind.Restorer, "Прогулка", DateTimeOffset.UtcNow);
        dbContext.EnergyEvents.AddRange(olderEvent, newerEvent);
        await dbContext.SaveChangesAsync();
        var service = new EnergyEventService(dbContext, new FixedCurrentUser(OwnerId));

        var events = await service.GetAllAsync(CancellationToken.None);

        events.Should().HaveCount(2);
        events.Select(item => item.Id).Should().ContainInOrder(newerEvent.Id, olderEvent.Id);
        events.Select(item => item.Kind).Should().ContainInOrder("restorer", "drainer");
    }

    [Fact]
    public async Task GetAllAsync_excludes_events_owned_by_other_users()
    {
        await using var dbContext = CreateDbContext();
        var ownEvent = CreateEntity(EnergyEventKind.Drainer, "Своё", DateTimeOffset.UtcNow);
        var foreignEvent = CreateEntity(EnergyEventKind.Drainer, "Чужое", DateTimeOffset.UtcNow);
        foreignEvent.OwnerId = Guid.CreateVersion7();
        dbContext.EnergyEvents.AddRange(ownEvent, foreignEvent);
        await dbContext.SaveChangesAsync();
        var service = new EnergyEventService(dbContext, new FixedCurrentUser(OwnerId));

        var events = await service.GetAllAsync(CancellationToken.None);

        events.Should().ContainSingle(item => item.Id == ownEvent.Id);
    }

    [Fact]
    public async Task DeleteAsync_removes_existing_event()
    {
        await using var dbContext = CreateDbContext();
        var entity = CreateEntity(EnergyEventKind.Drainer, "Встреча", DateTimeOffset.UtcNow);
        dbContext.EnergyEvents.Add(entity);
        await dbContext.SaveChangesAsync();
        var service = new EnergyEventService(dbContext, new FixedCurrentUser(OwnerId));

        var deleted = await service.DeleteAsync(entity.Id, CancellationToken.None);

        deleted.Should().BeTrue();
        (await dbContext.EnergyEvents.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task DeleteAsync_cannot_delete_event_owned_by_another_user()
    {
        await using var dbContext = CreateDbContext();
        var entity = CreateEntity(EnergyEventKind.Drainer, "Чужое", DateTimeOffset.UtcNow);
        entity.OwnerId = Guid.CreateVersion7();
        dbContext.EnergyEvents.Add(entity);
        await dbContext.SaveChangesAsync();
        var service = new EnergyEventService(dbContext, new FixedCurrentUser(OwnerId));

        var deleted = await service.DeleteAsync(entity.Id, CancellationToken.None);

        deleted.Should().BeFalse();
        (await dbContext.EnergyEvents.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task DeleteAsync_returns_false_when_event_does_not_exist()
    {
        await using var dbContext = CreateDbContext();
        var service = new EnergyEventService(dbContext, new FixedCurrentUser(OwnerId));

        var deleted = await service.DeleteAsync(Guid.NewGuid(), CancellationToken.None);

        deleted.Should().BeFalse();
        (await dbContext.EnergyEvents.CountAsync()).Should().Be(0);
    }

    private static BeOkDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<BeOkDbContext>()
            .UseInMemoryDatabase($"energy-events-{Guid.NewGuid()}")
            .Options;

        return new BeOkDbContext(options);
    }

    private static EnergyEvent CreateEntity(EnergyEventKind kind, string type, DateTimeOffset createdAt)
    {
        return new EnergyEvent
        {
            Id = Guid.CreateVersion7(),
            OwnerId = OwnerId,
            Kind = kind,
            Type = type,
            Context = "Тестовый контекст",
            Impact = 3,
            Effort = kind == EnergyEventKind.Restorer ? 2 : null,
            CreatedAt = createdAt,
        };
    }
}

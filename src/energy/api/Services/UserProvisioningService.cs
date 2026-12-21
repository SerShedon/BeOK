using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Services;

public interface IUserProvisioningService
{
    Task<Guid> EnsureUserAsync(string externalId, string username, CancellationToken cancellationToken);
}

public sealed class UserProvisioningService : IUserProvisioningService
{
    private readonly BeOkDbContext _dbContext;

    public UserProvisioningService(BeOkDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Guid> EnsureUserAsync(
        string externalId,
        string username,
        CancellationToken cancellationToken)
    {
        var existing = await _dbContext.Users
            .FirstOrDefaultAsync(item => item.ExternalId == externalId, cancellationToken);

        if (existing is not null)
        {
            return existing.Id;
        }

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            ExternalId = externalId,
            Username = username,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return user.Id;
    }
}

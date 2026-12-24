using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_users_ExternalId",
        })
        {
            // A concurrent first request created the owner. Do not retry this insert
            // on the next SaveChanges when the same request writes domain data.
            _dbContext.Entry(user).State = EntityState.Detached;
            return await _dbContext.Users
                .Where(item => item.ExternalId == externalId)
                .Select(item => item.Id)
                .SingleAsync(cancellationToken);
        }

        return user.Id;
    }
}

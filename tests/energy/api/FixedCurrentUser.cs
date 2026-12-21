using BeOk.Energy.Api.Services;

namespace BeOk.Energy.Api.Tests;

/// <summary>
/// Fixed current user for service unit tests that do not exercise HTTP/auth.
/// </summary>
public sealed class FixedCurrentUser(Guid userId) : ICurrentUserAccessor
{
    public Guid UserId { get; } = userId;
}

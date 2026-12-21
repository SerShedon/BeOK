namespace BeOk.Energy.Api.Services;

/// <summary>
/// Provides the internal identifier of the authenticated user for the current request.
/// </summary>
public interface ICurrentUserAccessor
{
    Guid UserId { get; }
}

/// <summary>
/// Accessor backed by the request's <c>HttpContext</c> items (set by the user provisioning middleware).
/// </summary>
public sealed class CurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid UserId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.Items[UserContextItemKey] as Guid?;
            if (value is null || value == Guid.Empty)
            {
                throw new InvalidOperationException(
                    "Authenticated user is not available for the current request.");
            }

            return value.Value;
        }
    }

    private const string UserContextItemKey = "BeOk.CurrentUserId";
}

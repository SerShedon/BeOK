using BeOk.Energy.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Extensions;

/// <summary>
/// After authentication, ensures the authenticated identity exists in the local <c>users</c>
/// table and exposes its internal id to the request scope via <see cref="ICurrentUserAccessor"/>.
/// </summary>
public sealed class UserProvisioningMiddleware
{
    private const string UserIdItemKey = "BeOk.CurrentUserId";

    private readonly RequestDelegate _next;

    public UserProvisioningMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IUserProvisioningService provisioningService)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var externalId = context.User.FindFirst("sub")?.Value
                ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (!string.IsNullOrWhiteSpace(externalId))
            {
                var username = context.User.FindFirst("preferred_username")?.Value
                    ?? context.User.Identity!.Name
                    ?? "user";

                Guid userId;
                try
                {
                    userId = await provisioningService.EnsureUserAsync(externalId, username, context.RequestAborted);
                }
                catch (DbUpdateException)
                {
                    // Concurrent first-time provisioning: unique index on ExternalId wins, re-read.
                    userId = await provisioningService.EnsureUserAsync(externalId, username, context.RequestAborted);
                }

                context.Items[UserIdItemKey] = userId;
            }
        }

        await _next(context);
    }
}

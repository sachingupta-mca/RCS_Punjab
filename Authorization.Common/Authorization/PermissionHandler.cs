using Microsoft.AspNetCore.Authorization;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Authorization.Common.Authorization;

public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IPermissionApiClient _client;

    public PermissionHandler(IPermissionApiClient client)
    {
        _client = client;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (!context.User.Identity?.IsAuthenticated ?? true) return;

        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId)) return;

        var hasPermission = await _client.HasPermissionAsync(userId, requirement.PermissionKey);

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Authorization.Common.Authorization;

public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IPermissionApiClient _client;
    private readonly IMemoryCache _cache;

    public PermissionHandler(IPermissionApiClient client, IMemoryCache cache)
    {
        _client = client;
        _cache = cache;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (!context.User.Identity?.IsAuthenticated ?? true) return;

        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId)) return;

        string cacheKey = $"perm:{userId}:{requirement.PermissionKey}";

        if (!_cache.TryGetValue(cacheKey, out bool hasPermission))
        {
            hasPermission = await _client.HasPermissionAsync(userId, requirement.PermissionKey);
            _cache.Set(cacheKey, hasPermission, TimeSpan.FromMinutes(5));
        }

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}
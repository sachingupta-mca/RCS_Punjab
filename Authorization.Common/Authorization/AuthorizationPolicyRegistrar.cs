using Microsoft.AspNetCore.Authorization;
using System.Reflection;

namespace Authorization.Common.Authorization;

public static class AuthorizationPolicyRegistrar
{
    public static void RegisterPolicies(AuthorizationOptions options)
    {
        var permissionFields = typeof(AppPermissions).GetFields(BindingFlags.Public | BindingFlags.Static);
        foreach (var field in permissionFields)
        {
            var value = (string)field.GetValue(null)!;
            options.AddPolicy(value, policy => policy.Requirements.Add(new PermissionRequirement(value)));
        }
    }
}
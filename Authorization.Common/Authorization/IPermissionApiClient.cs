using System;
using System.Threading.Tasks;

namespace Authorization.Common.Authorization;

public interface IPermissionApiClient
{
    Task<bool> HasPermissionAsync(Guid userId, string permissionKey);
}
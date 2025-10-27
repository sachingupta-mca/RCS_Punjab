using UserManagementService.DTOs;
using UserManagementService.ViewModels;

namespace UserManagementService.Services.Interface
{
    public interface IPermissionService
    {
        Task<IEnumerable<PermissionDto>> GetAllAsync();
        Task<PermissionDto?> GetByIdAsync(Guid id);
        Task<PermissionDto?> GetByKeyAsync(string permissionKey);
        Task CreateAsync(PermissionDto dto);
        Task UpdateAsync(Guid id, PermissionDto dto);
        Task DeleteAsync(Guid id);
    }
}

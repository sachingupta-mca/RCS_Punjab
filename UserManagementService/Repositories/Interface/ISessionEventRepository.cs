using UserManagementService.DTOs;
using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface ISessionEventRepository
    {
        Task LogEventAsync(SessionEventDto dto);
    }
}

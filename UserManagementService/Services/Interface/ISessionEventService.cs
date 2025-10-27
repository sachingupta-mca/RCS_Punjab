using UserManagementService.DTOs;
using UserManagementService.Entities;

namespace UserManagementService.Services.Interface
{
    public interface ISessionEventService
    {
        Task LogEventAsync(SessionEventDto dto);
    }
}

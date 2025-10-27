using Dapper;
using System.Data;
using System.Reflection;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services.Interface;

namespace UserManagementService.Services
{
    public class SessionEventService : ISessionEventService
    {
        private readonly ISessionEventRepository _sessionEventRepository;

        public SessionEventService(ISessionEventRepository sessionEventRepository)
        {
            _sessionEventRepository = sessionEventRepository;
        }

        public async Task LogEventAsync(SessionEventDto dto)
        {
            await _sessionEventRepository.LogEventAsync(dto);
        }
    }
}

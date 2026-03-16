using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface IAuditTypeMasterService
    {
        Task<IEnumerable<AuditTypeMasterDto>> GetAllAsync();
    }
}

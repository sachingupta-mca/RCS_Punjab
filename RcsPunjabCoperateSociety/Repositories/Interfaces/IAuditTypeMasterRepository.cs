using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IAuditTypeMasterRepository
    {
        Task<IEnumerable<AuditTypeMaster>> GetAllAsync();
        Task<AuditTypeMaster?> GetByIdAsync(int id);
    }
}

using System;
using System.Threading.Tasks;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IDashboardTaskRepository
    {
        Task CreateAsync(
            Guid societyId,
            string taskType,
            Guid referenceId,
            string title,
            string description);
    }
}

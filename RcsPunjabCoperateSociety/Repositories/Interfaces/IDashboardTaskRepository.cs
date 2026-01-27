using System;
using System.Threading.Tasks;

namespace Repositories.Interfaces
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

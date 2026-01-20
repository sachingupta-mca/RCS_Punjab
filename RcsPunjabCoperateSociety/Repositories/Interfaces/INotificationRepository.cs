using System;
using System.Threading.Tasks;

namespace Repositories.Interfaces
{
    public interface INotificationRepository
    {
        Task CreateAsync(
            Guid? userId,
            Guid? societyId,
            string title,
            string message,
            string referenceType,
            Guid referenceId,
            string? actionUrl);
    }
}

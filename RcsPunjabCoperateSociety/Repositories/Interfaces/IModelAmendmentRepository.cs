using System;
using System.Threading.Tasks;

namespace Repositories.Interfaces
{
    public interface IModelAmendmentRepository
    {
        Task<Guid> CreateAsync(
            string title,
            string description,
            string pdfPath,
            Guid createdBy);

        Task<IEnumerable<dynamic>> GetAllAsync();

        Task<dynamic?> GetByIdAsync(Guid modelAmendmentId);
    }
}

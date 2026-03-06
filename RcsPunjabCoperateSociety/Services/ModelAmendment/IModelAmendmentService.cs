using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RcsPunjabCoperateSociety.Services.ModelAmendment
{
    public interface IModelAmendmentService
    {
        Task<Guid> CreateAndPushAsync(
            string title,
            string description,
            string pdfPath,
            Guid createdBy,
            IEnumerable<Guid> targetSocietyIds);
            
        Task<IEnumerable<dynamic>> GetAllAsync();

        Task<dynamic?> GetByIdAsync(Guid modelAmendmentId);
    }
}

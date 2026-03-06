using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface IModelAmendmentTargetRepository
    {
        Task InsertTargetsAsync(
            Guid modelAmendmentId,
            IEnumerable<Guid> societyIds);
    }
}

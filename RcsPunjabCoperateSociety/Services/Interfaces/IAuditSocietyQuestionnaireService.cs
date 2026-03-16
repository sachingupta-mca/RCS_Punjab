using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface IAuditSocietyQuestionnaireService
{
    Task<IReadOnlyCollection<AuditSocietyQuestionnaireDto>> GetByAuditCalendarIdAsync(Guid auditCalendarId, CancellationToken cancellationToken);
}
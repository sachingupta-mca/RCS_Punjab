using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface IAuditSocietyQuestionnaireRepository
{
    Task<IReadOnlyCollection<AuditSocietyQuestionnaire>> GetByAuditCalendarIdAsync(Guid auditCalendarId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AuditSocietyQuestionnaire>> GetAllAsync(CancellationToken cancellationToken);
}
using Dapper;
using System.Data;

using RcsPunjabCoperateSociety.Models.SocietyAmendment;

namespace RcsPunjabCoperateSociety.Repositories.SocietyAmendment
{
    public class SocietyAmendmentHistoryRepository : ISocietyAmendmentHistoryRepository
    {
         


private readonly IDbConnection _connection;

public SocietyAmendmentHistoryRepository(IDbConnection connection)
{
    _connection = connection;
}

        public async Task InsertAsync(SocietyAmendmentHistory history)
        {
            const string sql = @"
                INSERT INTO society_amendment_history
                (amendment_id, action, from_status, to_status,
                 performed_by, performed_role, pending_with_role, remarks)
                VALUES
                (@AmendmentId, @Action, @FromStatus, @ToStatus,
                 @PerformedBy, @PerformedRole, @PendingWithRole, @Remarks);
            ";

            await _connection.ExecuteAsync(sql, history);
        }
    }
}

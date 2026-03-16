using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class ModelAmendmentTargetRepository : IModelAmendmentTargetRepository
    {
        private readonly IDbConnection _connection;

        public ModelAmendmentTargetRepository(IDbConnection connection)
        {
            _connection = connection;
        }

        public async Task InsertTargetsAsync(
            Guid modelAmendmentId,
            IEnumerable<Guid> societyIds)
        {
            var sql = @"
                INSERT INTO model_amendment_targets (model_amendment_id, society_id)
                VALUES (@ModelAmendmentId, @SocietyId)
                ON CONFLICT DO NOTHING;
            ";

            foreach (var societyId in societyIds)
            {
                await _connection.ExecuteAsync(sql, new
                {
                    ModelAmendmentId = modelAmendmentId,
                    SocietyId = societyId
                });
            }
        }
    }
}

using Dapper;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using System.Data;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class CommitteeRepository : ICommitteeRepository
    {
        private readonly IDbConnection _db;

        public CommitteeRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task<Society> GetByIdAsync(long societyId)
        {
            string sql = @"
            SELECT id,
                   society_type AS SocietyType,
                   annual_income AS AnnualIncome,
                   jurisdiction_id AS JurisdictionId
            FROM societies
            WHERE id = @societyId";

            return await _db.QueryFirstOrDefaultAsync<Society>(
                sql, new 
                {
                    societyId
                });
        }
        public async Task<long> GetOfficerId(string designation, long jurisdictionId)
        {
            string sql = @"
            SELECT id
            FROM officers
            WHERE designation = @designation
            AND jurisdiction_id = @jurisdictionId
            AND is_active = true
            LIMIT 1";

            return await _db.ExecuteScalarAsync<long>(sql, new
            {
                designation,
                jurisdictionId
            });
        }
        public async Task<long> SaveAsync(Committee committee)
        {
            using var tx = _db.BeginTransaction();

            try
            {
                string committeeSql = @"
                INSERT INTO committees (society_id, created_on)
                VALUES (@SocietyId, NOW())
                RETURNING id";

                long committeeId = await _db.ExecuteScalarAsync<long>(
                    committeeSql,
                    new { committee.SocietyId },
                    tx);

                string memberSql = @"
                INSERT INTO committee_members
                (committee_id, role, designation, officer_id)
                VALUES (@CommitteeId, @Role, @Designation, @OfficerId)";

                foreach (var m in committee.Members)
                {
                    await _db.ExecuteAsync(memberSql, new
                    {
                        CommitteeId = committeeId,
                        m.Role,
                        m.Designation,
                        m.OfficerId
                    }, tx);
                }

                tx.Commit();
                return committeeId;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }

}

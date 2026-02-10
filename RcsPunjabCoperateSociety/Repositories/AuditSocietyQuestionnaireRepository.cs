using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.Helpers; // Assuming DbConnectionFactory is here or similar
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class AuditSocietyQuestionnaireRepository : IAuditSocietyQuestionnaireRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<AuditSocietyQuestionnaireRepository> _logger;

    public AuditSocietyQuestionnaireRepository(
        IDbConnectionFactory connectionFactory, 
        ILogger<AuditSocietyQuestionnaireRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<AuditSocietyQuestionnaire>> GetByAuditCalendarIdAsync(Guid auditCalendarId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT q.id AS Id,
                q.society_type_id AS SocietyTypeId,
                q.question AS Question, 
                q.created_at AS CreatedAt,
                q.updated_at AS UpdatedAt
            FROM audit_society_questionnaire q
        INNER JOIN society_master sm ON q.society_type_id = sm.type_of_society_id
        INNER JOIN audit_calendar ac ON sm.society_id = ac.society_id
            WHERE ac.calendar_id = @AuditCalendarId
        ORDER BY q.created_at;"; 

        var result = await connection.QueryAsync<AuditSocietyQuestionnaire>(
            sql, 
            new { AuditCalendarId = auditCalendarId }
        );

        return result.ToList();
    }

    public async Task<IReadOnlyCollection<AuditSocietyQuestionnaire>> GetAllAsync(CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT id AS Id,
                   society_type_id AS SocietyTypeId,
                   question AS Question,
                   created_at AS CreatedAt
              FROM audit_society_questionnaire;";

        var result = await connection.QueryAsync<AuditSocietyQuestionnaire>(sql);
        return result.ToList();
    }

    private static async Task OpenConnectionAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        if (connection is DbConnection dbConnection)
        {
            await dbConnection.OpenAsync(cancellationToken);
        }
        else
        {
            connection.Open();
        }
    }
}
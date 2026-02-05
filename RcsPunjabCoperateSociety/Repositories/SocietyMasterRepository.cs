using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models.Societies;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class SocietyMasterRepository : ISocietyMasterRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public SocietyMasterRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Guid> UpsertFromApplicationAsync(
        Guid applicationId,
        DateTime registrationDate,
        Guid actorUserId,
        SocietyCertificateInfo? certificate,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();

        try
        {
            const string upsertSql = @"
WITH source AS (
    SELECT
        ar.application_id,
        ar.application_number,
        ar.applicant_user_id,
        scd.proposed_society_name,
        scd.proposed_registered_address,
        scd.area_of_operations,
        scd.type_of_society_id,
        scd.applicable_act_id,
        scd.district_id
    FROM application_registration ar
    JOIN society_contact_details scd ON scd.application_id = ar.application_id
    WHERE ar.application_id = @ApplicationId
)
INSERT INTO society_master (
    society_id,
    application_id,
    society_name,
    registration_number,
    registration_date,
    status,
    registered_address,
    area_of_operations,
    type_of_society_id,
    applicable_act_id,
    district_id,
    certificate_number,
    certificate_path,
    certificate_issued_on,
    certificate_issued_by,
    created_on,
    created_by)
SELECT
    uuid_generate_v4(),
    source.application_id,
    source.proposed_society_name,
    source.application_number,
    @RegistrationDate,
    'ACTIVE',
    source.proposed_registered_address,
    source.area_of_operations,
    source.type_of_society_id,
    source.applicable_act_id,
    source.district_id,
    @CertificateNumber,
    @CertificatePath,
    @CertificateIssuedOn,
    @CertificateIssuedBy,
    NOW(),
    @CreatedBy
FROM source
ON CONFLICT (application_id) DO UPDATE
SET society_name = EXCLUDED.society_name,
    registration_number = EXCLUDED.registration_number,
    registration_date = EXCLUDED.registration_date,
    status = EXCLUDED.status,
    registered_address = EXCLUDED.registered_address,
    area_of_operations = EXCLUDED.area_of_operations,
    type_of_society_id = EXCLUDED.type_of_society_id,
    applicable_act_id = EXCLUDED.applicable_act_id,
    district_id = EXCLUDED.district_id,
    certificate_number = COALESCE(EXCLUDED.certificate_number, society_master.certificate_number),
    certificate_path = COALESCE(EXCLUDED.certificate_path, society_master.certificate_path),
    certificate_issued_on = COALESCE(EXCLUDED.certificate_issued_on, society_master.certificate_issued_on),
    certificate_issued_by = COALESCE(EXCLUDED.certificate_issued_by, society_master.certificate_issued_by)
RETURNING society_id;";

            var societyId = await connection.ExecuteScalarAsync<Guid>(new CommandDefinition(
                upsertSql,
                new
                {
                    ApplicationId = applicationId,
                    RegistrationDate = registrationDate.Date,
                    CertificateNumber = certificate?.CertificateNumber,
                    CertificatePath = certificate?.CertificatePath,
                    CertificateIssuedOn = certificate?.CertificateIssuedOn,
                    CertificateIssuedBy = certificate?.CertificateIssuedBy ?? (actorUserId == Guid.Empty ? (Guid?)null : actorUserId),
                    CreatedBy = actorUserId == Guid.Empty ? (Guid?)null : actorUserId
                },
                transaction: transaction,
                cancellationToken: cancellationToken));

            const string mapSql = @"
INSERT INTO society_user_map (
    society_id,
    user_id,
    is_primary,
    created_on,
    created_by)
SELECT
    @SocietyId,
    ar.applicant_user_id,
    TRUE,
    NOW(),
    @CreatedBy
FROM application_registration ar
WHERE ar.application_id = @ApplicationId
ON CONFLICT (society_id, user_id) DO NOTHING;";

            await connection.ExecuteAsync(new CommandDefinition(
                mapSql,
                new
                {
                    SocietyId = societyId,
                    ApplicationId = applicationId,
                    CreatedBy = actorUserId == Guid.Empty ? (Guid?)null : actorUserId
                },
                transaction: transaction,
                cancellationToken: cancellationToken));

            const string roleAssignSql = @"
WITH applicant_user AS (
    SELECT applicant_user_id AS user_id
    FROM application_registration
    WHERE application_id = @ApplicationId
),
society_role AS (
    SELECT id AS role_id
    FROM roles
    WHERE role_key = 'societyuser'
)
INSERT INTO user_roles (user_id, role_id)
SELECT au.user_id, sr.role_id
FROM applicant_user au
JOIN society_role sr ON TRUE
WHERE NOT EXISTS (
    SELECT 1
    FROM user_roles ur
    WHERE ur.user_id = au.user_id
      AND ur.role_id = sr.role_id
);

WITH applicant_user AS (
    SELECT applicant_user_id AS user_id
    FROM application_registration
    WHERE application_id = @ApplicationId
),
applicant_role AS (
    SELECT id AS role_id
    FROM roles
    WHERE role_key = 'applicant'
)
DELETE FROM user_roles ur
USING applicant_user au, applicant_role ar
WHERE ur.user_id = au.user_id
  AND ur.role_id = ar.role_id;";

            await connection.ExecuteAsync(new CommandDefinition(
                roleAssignSql,
                new { ApplicationId = applicationId },
                transaction: transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return societyId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<IReadOnlyCollection<SocietySummaryDto>> GetSocietiesForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT
                sm.society_id AS SocietyId,
                sm.society_name AS SocietyName,
                sm.registration_number AS RegistrationNumber,
                sm.status AS Status
            FROM society_user_map sum
            JOIN society_master sm ON sm.society_id = sum.society_id
            WHERE sum.user_id = @UserId
            AND sum.is_active = TRUE
            ORDER BY sm.society_name;";

        var rows = await connection.QueryAsync<SocietySummaryDto>(new CommandDefinition(
            sql,
            new { UserId = userId },
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyCollection<SocietySummaryDto>> GetAllSocietiesAsync(
        string? search,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
SELECT
    sm.society_id AS SocietyId,
    sm.society_name AS SocietyName,
    sm.registration_number AS RegistrationNumber,
    sm.status AS Status
FROM society_master sm
WHERE (@Search IS NULL OR sm.society_name ILIKE '%' || @Search || '%'
    OR sm.registration_number ILIKE '%' || @Search || '%')
ORDER BY sm.society_name;";

        var rows = await connection.QueryAsync<SocietySummaryDto>(new CommandDefinition(
            sql,
            new { Search = search },
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyCollection<SocietySummaryDto>> GetSocietiesForInspectorAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        const string sql = @"
            SELECT
                sm.society_id AS SocietyId,
                sm.society_name AS SocietyName,
                sm.registration_number AS RegistrationNumber,
                sm.status AS Status
            FROM society_master sm
            INNER JOIN users usr ON sm.block_id = usr.block::integer
            WHERE usr.id = @UserId
            AND NOT EXISTS (
                SELECT 1
                FROM audit_calendar ac
                WHERE ac.society_id = sm.society_id
                AND ac.status <> 'AC_DRAFT'
            )
            ORDER BY sm.society_name;";

        var rows = await connection.QueryAsync<SocietySummaryDto>(new CommandDefinition(
            sql,
            new { UserId = userId },
            cancellationToken: cancellationToken));

        return rows.ToList();    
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

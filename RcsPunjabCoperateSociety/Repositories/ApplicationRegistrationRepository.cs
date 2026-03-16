using System;
using System.Text.Json;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using Dapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Models.Workflow;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class ApplicationRegistrationRepository : IApplicationRegistrationRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<ApplicationRegistrationRepository> _logger;
    public ApplicationRegistrationRepository(
        IDbConnectionFactory connectionFactory, 
        ILogger<ApplicationRegistrationRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<ApplicationRegistration> UpsertSocietyContactDetailsAsync(SocietyContactDetails contactDetails, Guid applicantUserId, Guid createdByUserId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();
        try
        {


            var applicationId = contactDetails.ApplicationId == Guid.Empty ? Guid.NewGuid() : contactDetails.ApplicationId;
            var applicationNumber = $"RCS-{DateTime.UtcNow:yyyyMMddHHmmssfff}";

            const string upsertApplicationSql = @"
                INSERT INTO application_registration (
                    application_id,
                    applicant_user_id,
                    status_id,
                    current_status_code,
                    assigned_role,
                    created_on,
                    created_by,
                    application_number,
                    last_updated_on,
                    last_updated_by)
                VALUES (
                    @ApplicationId,
                    @ApplicantUserId,
                    @StatusId,
                    @CurrentStatusCode,
                    @AssignedRole,
                    NOW(),
                    @CreatedBy,
                    @ApplicationNumber,
                    NOW(),
                    @CreatedBy)
                ON CONFLICT (application_id)
                DO UPDATE SET
                    last_updated_on = NOW(),
                    last_updated_by = EXCLUDED.last_updated_by;";

            await connection.ExecuteAsync(upsertApplicationSql, new
            {
                ApplicationId = applicationId,
                ApplicantUserId = applicantUserId,
                StatusId = ApplicationStatusConstants.Draft,
                CurrentStatusCode = WorkflowStatusCodes.Draft,
                AssignedRole = WorkflowActorRoles.Applicant,
                CreatedBy = createdByUserId,
                ApplicationNumber = applicationNumber
            }, transaction);

            const string upsertContactSql = @"
                INSERT INTO society_contact_details (
                    application_id, proposed_society_name, type_of_society_id, applicable_act_id, area_of_operations, district_id, block_id, primary_contact_person_name, contact_mobile, society_email, proposed_registered_address, pin_code, updated_on, updated_by)
                VALUES (
                    @ApplicationId, @ProposedSocietyName, @TypeOfSocietyId, @ApplicableActId, @AreaOfOperations, @DistrictId, @BlockId, @PrimaryContactPersonName, @ContactMobile, @SocietyEmail, @ProposedRegisteredAddress, @PinCode, NOW(), @UpdatedBy)
                ON CONFLICT (application_id)
                DO UPDATE SET
                    proposed_society_name = EXCLUDED.proposed_society_name, type_of_society_id = EXCLUDED.type_of_society_id, applicable_act_id = EXCLUDED.applicable_act_id, area_of_operations = EXCLUDED.area_of_operations, district_id = EXCLUDED.district_id, block_id = EXCLUDED.block_id, primary_contact_person_name = EXCLUDED.primary_contact_person_name, contact_mobile = EXCLUDED.contact_mobile, society_email = EXCLUDED.society_email, proposed_registered_address = EXCLUDED.proposed_registered_address, pin_code = EXCLUDED.pin_code, updated_on = NOW(), updated_by = EXCLUDED.updated_by;";

            await connection.ExecuteAsync(upsertContactSql, new
            {
                ApplicationId = applicationId,
                contactDetails.ProposedSocietyName,
                contactDetails.TypeOfSocietyId,
                contactDetails.ApplicableActId,
                contactDetails.AreaOfOperations,
                contactDetails.DistrictId,
                contactDetails.BlockId,
                contactDetails.PrimaryContactPersonName,
                contactDetails.ContactMobile,
                contactDetails.SocietyEmail,
                contactDetails.ProposedRegisteredAddress,
                contactDetails.PinCode,
                UpdatedBy = createdByUserId
            }, transaction);

            transaction.Commit();
            return await GetInternalAsync(connection, applicationId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while upserting society contact details for application {ApplicationId}", contactDetails.ApplicationId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task<ApplicationRegistration> UpsertMembersAsync(Guid applicationId, Guid updatedByUserId, IEnumerable<MemberDetail> members, string? memberCsvFileUrl, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();
        try
        {
            const string updateApplicationAuditSql = @"
                UPDATE application_registration
                   SET last_updated_on = NOW(),    last_updated_by = @UpdatedBy
                 WHERE application_id = @ApplicationId;";

            await connection.ExecuteAsync(updateApplicationAuditSql, new
            {
                ApplicationId = applicationId,
                UpdatedBy = updatedByUserId
            }, transaction);

            const string upsertMembersSql = @"
                INSERT INTO members_details (
                    member_id, application_id, full_name, aadhaar, full_address, share_capital, designation_id, fathers_name, age, occupation, gender, photo_url, signature_url, created_on, created_by, updated_on, updated_by)
                SELECT  
                    (x.member_id)::uuid, 
                    (x.application_id)::uuid, 
                    x.full_name, 
                    x.aadhaar, 
                    x.full_address, 
                    x.share_capital, 
                    x.designation_id, 
                    x.fathers_name,
                    x.age,
                    x.occupation,
                    x.gender, 
                    x.photo_url,
                    x.signature_url,
                    COALESCE((x.created_on)::timestamp, NOW()), 
                    (x.created_by)::uuid, 
                    NOW(), 
                    @UpdatedBy
                FROM jsonb_to_recordset(@Json::jsonb) AS x(
                    member_id text, 
                    application_id text, 
                    full_name text, 
                    aadhaar text, 
                    full_address text, 
                    share_capital numeric, 
                    designation_id int, 
                    fathers_name text,
                    age int,
                    occupation text,
                    gender text,
                    photo_url text,
                    signature_url text,
                    created_on text, 
                    created_by text)
                ON CONFLICT (member_id)
                DO UPDATE SET
                    full_name = EXCLUDED.full_name, 
                    aadhaar = EXCLUDED.aadhaar, 
                    full_address = EXCLUDED.full_address, 
                    share_capital = EXCLUDED.share_capital, 
                    designation_id = EXCLUDED.designation_id, 
                    fathers_name = EXCLUDED.fathers_name,
                    age = EXCLUDED.age,
                    occupation = EXCLUDED.occupation,
                    gender = EXCLUDED.gender,
                    photo_url = EXCLUDED.photo_url,
                    signature_url = EXCLUDED.signature_url,
                    updated_on = NOW(), 
                    updated_by = EXCLUDED.updated_by;";

            var jsonMembers = JsonSerializer.Serialize(members.Select(m => new
            {
                member_id = m.MemberId == Guid.Empty ? Guid.NewGuid() : m.MemberId,
                application_id = m.ApplicationId,
                full_name = m.FullName,
                aadhaar = m.Aadhaar,
                full_address = m.FullAddress,
                share_capital = m.ShareCapital,
                designation_id = m.DesignationId,
                fathers_name = m.FathersName,
                age = m.Age,
                occupation = m.Occupation,
                gender = m.Gender,
                photo_url = m.PhotoUrl,
                signature_url = m.SignatureUrl,
                created_on = m.CreatedOn == default ? (DateTime?)null : m.CreatedOn,
                created_by = m.CreatedBy
            }));

            await connection.ExecuteAsync(upsertMembersSql, new { Json = jsonMembers, UpdatedBy = updatedByUserId }, transaction);

            if (!string.IsNullOrWhiteSpace(memberCsvFileUrl))
            {
                const string upsertCsvSql = @"
                    INSERT INTO member_csv_uploads (application_id, file_url, uploaded_on, uploaded_by)
                    VALUES (@ApplicationId, @FileUrl, NOW(), @UploadedBy)
                    ON CONFLICT (application_id)
                    DO UPDATE SET
                        file_url = EXCLUDED.file_url, uploaded_on = NOW(), uploaded_by = EXCLUDED.uploaded_by;";

                await connection.ExecuteAsync(upsertCsvSql, new
                {
                    ApplicationId = applicationId, 
                    FileUrl = memberCsvFileUrl, 
                    UploadedBy = updatedByUserId
                }, transaction);
            }

            transaction.Commit();
            return await GetInternalAsync(connection, applicationId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while upserting members for application {ApplicationId}", applicationId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task<ApplicationRegistration> UpsertDocumentsAndFeesAsync(Guid applicationId, Guid updatedByUserId, IEnumerable<DocumentUploadDetail> documents, FeeDetail feeDetail, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();
        try
        {
            const string updateApplicationAuditSql = @"
                UPDATE application_registration
                   SET last_updated_on = NOW(),    last_updated_by = @UpdatedBy
                 WHERE application_id = @ApplicationId;";

            await connection.ExecuteAsync(updateApplicationAuditSql, new
            {
                ApplicationId = applicationId,
                UpdatedBy = updatedByUserId
            }, transaction);

            const string upsertDocumentsSql = @"
                INSERT INTO document_uploads_fee_details (
                    document_id, application_id, document_type_id, original_file_name, storage_path, file_size_bytes, uploaded_on, uploaded_by)
                SELECT 
                    (x.document_id)::uuid, 
                    (x.application_id)::uuid, 
                    x.document_type_id, 
                    x.original_file_name, 
                    x.storage_path, 
                    x.file_size_bytes, 
                    COALESCE((x.uploaded_on)::timestamp, NOW()), 
                    (x.uploaded_by)::uuid
                FROM jsonb_to_recordset(@Json::jsonb) AS x(
                    document_id text, 
                    application_id text, 
                    document_type_id int, 
                    original_file_name text, 
                    storage_path text, 
                    file_size_bytes bigint, 
                    uploaded_on text, 
                    uploaded_by text)
                ON CONFLICT (document_id)
                DO UPDATE SET
                    document_type_id = EXCLUDED.document_type_id, 
                    original_file_name = EXCLUDED.original_file_name, 
                    storage_path = EXCLUDED.storage_path, 
                    file_size_bytes = EXCLUDED.file_size_bytes, 
                    uploaded_on = NOW(), 
                    uploaded_by = EXCLUDED.uploaded_by;";

            var jsonDocuments = JsonSerializer.Serialize(documents.Select(d => new
            {
                document_id = d.DocumentId == Guid.Empty ? Guid.NewGuid() : d.DocumentId,
                application_id = d.ApplicationId,
                document_type_id = d.DocumentTypeId,
                original_file_name = d.OriginalFileName,
                storage_path = d.StoragePath,
                file_size_bytes = d.FileSizeBytes,
                uploaded_on = d.UploadedOn == default ? (DateTime?)null : d.UploadedOn,
                uploaded_by = d.UploadedBy
            }));

            await connection.ExecuteAsync(upsertDocumentsSql, new { Json = jsonDocuments }, transaction);

            const string upsertFeeSql = @"
                INSERT INTO fees_details (
                    application_id, total_members, share_capital, estimated_registration_fee, calculated_registration_fee, calculated_on, calculated_by)
                VALUES (
                    @ApplicationId, @TotalMembers, @ShareCapital, @EstimatedRegistrationFee, @CalculatedRegistrationFee, COALESCE(@CalculatedOn, NOW()), @CalculatedBy)
                ON CONFLICT (application_id)
                DO UPDATE SET
                    total_members = EXCLUDED.total_members, share_capital = EXCLUDED.share_capital, estimated_registration_fee = EXCLUDED.estimated_registration_fee, calculated_registration_fee = EXCLUDED.calculated_registration_fee, calculated_on = NOW(), calculated_by = EXCLUDED.calculated_by;";

            await connection.ExecuteAsync(upsertFeeSql, new
            {
                feeDetail.ApplicationId,
                feeDetail.TotalMembers,
                feeDetail.ShareCapital,
                feeDetail.EstimatedRegistrationFee,
                feeDetail.CalculatedRegistrationFee,
                CalculatedOn = feeDetail.CalculatedOn == default ? (DateTime?)null : feeDetail.CalculatedOn,
                feeDetail.CalculatedBy
            }, transaction);

            transaction.Commit();
            return await GetInternalAsync(connection, applicationId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while saving documents/fees for application {ApplicationId}", applicationId);
            transaction.Rollback();
            throw;
        }
    }


    public async Task UpdateApplicationStatusAsync(Guid applicationId, string status, string assignedRole, int registrationStatusId, Guid actorUserId, IDbTransaction transaction)
    {
         using var connection = _connectionFactory.CreateConnection();
        // await OpenConnectionAsync(connection, cancellationToken);
        // using var transaction = connection.BeginTransaction();
        
        const string updateRegistrationSql = @"
                    UPDATE application_registration
                    SET current_status_code = @ToStatusCode,
                        assigned_role = @AssignedRole,
                        status_id = @RegistrationStatusId,
                        last_updated_on = NOW(),
                        last_updated_by = @UpdatedBy
                    WHERE application_id = @ApplicationId;";
                // var registrationStatusId = MapRegistrationStatusId(plan.ToStatus);
                var updatedRows = await connection.ExecuteAsync(
                    updateRegistrationSql,
                    new
                    {
                        ApplicationId = applicationId,
                        ToStatusCode = status,
                        AssignedRole = assignedRole,
                        RegistrationStatusId = registrationStatusId,
                        UpdatedBy = actorUserId 
                    },
                    transaction);
                if (updatedRows == 0)
                {
                    throw new InvalidOperationException(
                        $"Application {applicationId} not found while updating workflow status.");
                }
                transaction.Commit();
            }
    
    

    public async Task<IReadOnlyCollection<DocumentRequirementStatus>> GetDocumentRequirementsAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT
                dt.document_type_id AS DocumentTypeId,
                dt.document_type_name AS DocumentTypeName,
                dt.description AS Description,
                doc.document_id AS DocumentId,
                doc.application_id AS ApplicationId,
                doc.document_type_id AS UploadedDocumentTypeId,
                doc.original_file_name AS OriginalFileName,
                doc.storage_path AS StoragePath,
                doc.file_size_bytes AS FileSizeBytes,
                doc.uploaded_on AS UploadedOn,
                doc.uploaded_by AS UploadedBy
            FROM document_type dt
            LEFT JOIN LATERAL (
                SELECT
                    dfd.document_id,
                    dfd.application_id,
                    dfd.document_type_id,
                    dfd.original_file_name,
                    dfd.storage_path,
                    dfd.file_size_bytes,
                    dfd.uploaded_on,
                    dfd.uploaded_by
                FROM document_uploads_fee_details dfd
                WHERE dfd.application_id = @ApplicationId
                  AND dfd.document_type_id = dt.document_type_id
                ORDER BY dfd.uploaded_on DESC
                LIMIT 1
            ) doc ON TRUE
            ORDER BY dt.document_type_id;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        var rows = await connection.QueryAsync<DocumentRequirementRow>(sql, new { ApplicationId = applicationId });
        return rows.Select(MapRequirementRow).ToList();
    }

    public async Task<DocumentUploadDetail?> GetDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT
                dfd.document_id AS DocumentId,
                dfd.application_id AS ApplicationId,
                dfd.document_type_id AS DocumentTypeId,
                COALESCE(doc_type.document_type_name, '') AS DocumentTypeName,
                dfd.original_file_name AS OriginalFileName,
                dfd.storage_path AS StoragePath,
                dfd.file_size_bytes AS FileSizeBytes,
                dfd.uploaded_on AS UploadedOn,
                dfd.uploaded_by AS UploadedBy
            FROM document_uploads_fee_details dfd
            LEFT JOIN document_type doc_type ON doc_type.document_type_id = dfd.document_type_id
            WHERE dfd.application_id = @ApplicationId AND dfd.document_id = @DocumentId
            LIMIT 1;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        return await connection.QueryFirstOrDefaultAsync<DocumentUploadDetail>(sql, new
        {
            ApplicationId = applicationId,
            DocumentId = documentId
        });
    }

    public async Task<DocumentUploadDetail> UpsertDocumentAsync(DocumentUploadDetail document, CancellationToken cancellationToken)
    {
        const string sql = @"
            WITH upserted AS (
                INSERT INTO document_uploads_fee_details (
                    document_id, application_id, document_type_id, original_file_name, storage_path, file_size_bytes, uploaded_on, uploaded_by)
                VALUES (
                    @DocumentId, @ApplicationId, @DocumentTypeId, @OriginalFileName, @StoragePath, @FileSizeBytes, COALESCE(@UploadedOn, NOW()), @UploadedBy)
                ON CONFLICT (document_id)
                DO UPDATE SET
                    document_type_id = EXCLUDED.document_type_id, original_file_name = EXCLUDED.original_file_name, storage_path = EXCLUDED.storage_path, file_size_bytes = EXCLUDED.file_size_bytes, uploaded_on = NOW(), uploaded_by = EXCLUDED.uploaded_by
                RETURNING document_id, application_id, document_type_id, original_file_name, storage_path, file_size_bytes, uploaded_on, uploaded_by
            )
            SELECT
                u.document_id AS DocumentId,
                u.application_id AS ApplicationId,
                u.document_type_id AS DocumentTypeId,
                COALESCE(doc_type.document_type_name, '') AS DocumentTypeName,
                u.original_file_name AS OriginalFileName,
                u.storage_path AS StoragePath,
                u.file_size_bytes AS FileSizeBytes,
                u.uploaded_on AS UploadedOn,
                u.uploaded_by AS UploadedBy
            FROM upserted u
            LEFT JOIN document_type doc_type ON doc_type.document_type_id = u.document_type_id;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        var documentId = document.DocumentId == Guid.Empty ? Guid.NewGuid() : document.DocumentId;
        return await connection.QuerySingleAsync<DocumentUploadDetail>(sql, new
        {
            DocumentId = documentId,
            document.ApplicationId,
            document.DocumentTypeId,
            document.OriginalFileName,
            document.StoragePath,
            document.FileSizeBytes,
            UploadedOn = document.UploadedOn == default ? (DateTime?)null : document.UploadedOn,
            document.UploadedBy
        });
    }

    public async Task<bool> DeleteDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken)
    {
        const string sql = @"
            DELETE FROM document_uploads_fee_details
             WHERE application_id = @ApplicationId
               AND document_id = @DocumentId;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        var affectedRows = await connection.ExecuteAsync(sql, new
        {
            ApplicationId = applicationId,
            DocumentId = documentId
        });
        return affectedRows > 0;
    }

    public async Task<ApplicationRegistration> SubmitApplicationAsync(Guid applicationId, Guid submittedByUserId, string? remarks, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();
        try
        {
            // 1. Fetch current status code before update
            const string getCurrentStatusSql = "SELECT current_status_code FROM application_registration WHERE application_id = @ApplicationId;";
            var oldStatusCode = await connection.ExecuteScalarAsync<string>(getCurrentStatusSql, new { ApplicationId = applicationId }, transaction);

            if (string.IsNullOrWhiteSpace(oldStatusCode))
            {
                throw new InvalidOperationException($"Application {applicationId} not found or has no status.");
            }



            // 2. Perform the update
            const string submitSql = @"
                UPDATE application_registration
                   SET status_id = @StatusId,
                       current_status_code = CASE
                           WHEN current_status_code = @ReturnedStatus THEN @ResubmittedStatus
                           ELSE @SubmittedStatus
                       END,
                       assigned_role = @AssignedRole,
                       submitted_on = NOW(),
                       submitted_by = @SubmittedBy,
                       submission_remarks = @SubmissionRemarks,
                       last_updated_on = NOW(),
                       last_updated_by = @SubmittedBy
                 WHERE application_id = @ApplicationId
                RETURNING current_status_code;"; // Returns the NEW status code

            var newStatusCode = await connection.ExecuteScalarAsync<string>(submitSql, new
            {
                StatusId = ApplicationStatusConstants.Submitted,
                SubmittedStatus = WorkflowStatusCodes.SubmittedNew,
                ResubmittedStatus = WorkflowStatusCodes.SubmittedResubmit,
                ReturnedStatus = WorkflowStatusCodes.ReturnedApplicant,
                AssignedRole = WorkflowActorRoles.DealingHand,
                SubmittedBy = submittedByUserId,
                SubmissionRemarks = remarks,
                ApplicationId = applicationId
            }, transaction);

            if (newStatusCode == null)
            {
                throw new InvalidOperationException($"Unable to submit application {applicationId} because it was not found.");
            }

            // 3. Record Workflow History
            // 3. Record Workflow History - MOVED TO SERVICE LAYER

            const string insertTimelineSql = @"
                INSERT INTO application_registration_timeline (
                    application_id, status_id, remarks, changed_on, changed_by)
                VALUES (
                    @ApplicationId, @StatusId, @Remarks, NOW(), @ChangedBy);";

            await connection.ExecuteAsync(insertTimelineSql, new
            {
                ApplicationId = applicationId,
                StatusId = ApplicationStatusConstants.Submitted,
                Remarks = remarks,
                ChangedBy = submittedByUserId
            }, transaction);

            transaction.Commit();
            return await GetInternalAsync(connection, applicationId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while submitting application {ApplicationId}", applicationId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task<ApplicationRegistration?> GetAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        return await GetInternalAsync(connection, applicationId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<ApplicationRegistration>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT
                ar.application_id AS ApplicationId,
                ar.applicant_user_id AS ApplicantUserId,
                ar.status_id AS StatusId,
                COALESCE(ast.status_name, '') AS StatusName,
                ar.current_status_code AS CurrentStatusCode,
                COALESCE(aws.display_name, '') AS CurrentStatusName,
                ar.created_on AS CreatedOn,
                ar.created_by AS CreatedBy,
                ar.submitted_on AS SubmittedOn,
                ar.submitted_by AS SubmittedBy,
                ar.application_number AS ApplicationNumber
            FROM application_registration ar
            LEFT JOIN application_status ast ON ast.status_id = ar.status_id
            LEFT JOIN application_workflow_status_master aws ON aws.status_code = ar.current_status_code
            WHERE ar.applicant_user_id = @ApplicantUserId
            ORDER BY ar.created_on DESC;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        var applications = await connection.QueryAsync<ApplicationRegistration>(sql, new { ApplicantUserId = applicantUserId });
        return applications.ToList();
    }

    public async Task<(IReadOnlyCollection<ApplicationRegistration> Items, int TotalCount)> GetByApplicantPagedAsync(
        Guid applicantUserId,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
    {
        const string baseSelect = @"
            FROM application_registration ar
            LEFT JOIN society_contact_details scd ON scd.application_id = ar.application_id
            LEFT JOIN application_status ast ON ast.status_id = ar.status_id
            LEFT JOIN application_workflow_status_master aws ON aws.status_code = ar.current_status_code
            WHERE ar.applicant_user_id = @ApplicantUserId";

        var normalizedSearch = string.IsNullOrWhiteSpace(search)
            ? null
            : $"%{search.Trim().ToLowerInvariant()}%";

        var searchClause = string.IsNullOrWhiteSpace(normalizedSearch)
            ? string.Empty
            : @"
            AND (
                LOWER(ar.application_number) LIKE @Search
                OR LOWER(CAST(ar.application_id AS TEXT)) LIKE @Search
                OR LOWER(COALESCE(scd.proposed_society_name, '')) LIKE @Search
            )";

        var countSql = $"SELECT COUNT(*) {baseSelect}{searchClause};";
        var itemsSql = $@"
            SELECT
                ar.application_id AS ApplicationId,
                ar.applicant_user_id AS ApplicantUserId,
                ar.status_id AS StatusId,
                COALESCE(ast.status_name, '') AS StatusName,
                ar.current_status_code AS CurrentStatusCode,
                COALESCE(aws.display_name, '') AS CurrentStatusName,
                ar.created_on AS CreatedOn,
                ar.created_by AS CreatedBy,
                ar.submitted_on AS SubmittedOn,
                ar.submitted_by AS SubmittedBy,
                ar.application_number AS ApplicationNumber
            {baseSelect}
            {searchClause}
            ORDER BY ar.created_on DESC
            LIMIT @PageSize OFFSET @Offset;";

        var offset = (pageNumber - 1) * pageSize;

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);

        var parameters = new
        {
            ApplicantUserId = applicantUserId,
            Search = normalizedSearch,
            PageSize = pageSize,
            Offset = offset
        };

        var total = await connection.ExecuteScalarAsync<int>(countSql, parameters);
        var items = await connection.QueryAsync<ApplicationRegistration>(itemsSql, parameters);
        return (items.ToList(), total);
    }

    public async Task<Guid> CreateSocietyFromApplicationAsync(
        Guid applicationId,
        DateTime registrationDate,
        string certificateNumber,
        string? certificatePath,
        DateTime? certificateIssuedOn,
        Guid issuedByUserId,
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
        scd.district_id,
        scd.block_id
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
    block_id,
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
    source.block_id,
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
                    CertificateNumber = certificateNumber,
                    CertificatePath = certificatePath,
                    CertificateIssuedOn = certificateIssuedOn ?? DateTime.UtcNow,
                    CertificateIssuedBy = issuedByUserId == Guid.Empty ? (Guid?)null : issuedByUserId,
                    CreatedBy = issuedByUserId == Guid.Empty ? (Guid?)null : issuedByUserId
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
                    CreatedBy = issuedByUserId == Guid.Empty ? (Guid?)null : issuedByUserId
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
            _logger.LogInformation("Successfully created society {SocietyId} from application {ApplicationId}", societyId, applicationId);
            return societyId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating society from application {ApplicationId}", applicationId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> DeleteAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        const string deleteSql = @"
            DELETE FROM application_registration
             WHERE application_id = @ApplicationId;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        var affectedRows = await connection.ExecuteAsync(deleteSql, new { ApplicationId = applicationId });
        return affectedRows > 0;
    }

    private async Task<ApplicationRegistration> GetInternalAsync(IDbConnection connection, Guid applicationId, CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT
                ar.application_id AS ApplicationId,
                ar.applicant_user_id AS ApplicantUserId,
                ar.status_id AS StatusId,
                COALESCE(ast.status_name, '') AS StatusName,
                ar.current_status_code AS CurrentStatusCode,
                COALESCE(aws.display_name, '') AS CurrentStatusName,
                ar.created_on AS CreatedOn,
                ar.created_by AS CreatedBy,
                ar.submitted_on AS SubmittedOn,
                ar.submitted_by AS SubmittedBy,
                ar.application_number AS ApplicationNumber
            FROM application_registration ar
            LEFT JOIN application_status ast ON ast.status_id = ar.status_id
            LEFT JOIN application_workflow_status_master aws ON aws.status_code = ar.current_status_code
            WHERE ar.application_id = @ApplicationId;

            SELECT
                scd.application_id AS ApplicationId,
                scd.proposed_society_name AS ProposedSocietyName,
                scd.type_of_society_id AS TypeOfSocietyId,
                COALESCE(tos.name, '') AS TypeOfSocietyName,
                scd.applicable_act_id AS ApplicableActId,
                COALESCE(aact.act_name, '') AS ApplicableActName,
                scd.area_of_operations AS AreaOfOperations,
                scd.district_id AS DistrictId,
                COALESCE(dst.name, '') AS DistrictName,
                scd.primary_contact_person_name AS PrimaryContactPersonName,
                scd.contact_mobile AS ContactMobile,
                scd.society_email AS SocietyEmail,
                scd.proposed_registered_address AS ProposedRegisteredAddress,
                scd.pin_code AS PinCode
            FROM society_contact_details scd
            LEFT JOIN primary_activities_master tos ON tos.id = scd.type_of_society_id
            LEFT JOIN applicable_acts aact ON aact.act_id = scd.applicable_act_id
            LEFT JOIN districts_master dst ON dst.district_code = scd.district_id
            WHERE scd.application_id = @ApplicationId;

            SELECT
                md.member_id AS MemberId,
                md.application_id AS ApplicationId,
                md.full_name AS FullName,
                md.aadhaar AS Aadhaar,
                md.full_address AS FullAddress,
                md.share_capital AS ShareCapital,
                md.designation_id AS DesignationId,
                md.fathers_name AS FathersName,
                md.age AS Age,
                md.occupation AS Occupation,
                md.gender AS Gender,
                COALESCE(desg.designation_name, '') AS DesignationName,
                md.created_on AS CreatedOn,
                md.created_by AS CreatedBy
            FROM members_details md
            LEFT JOIN designation desg ON desg.designation_id = md.designation_id
            WHERE md.application_id = @ApplicationId
            ORDER BY md.created_on;

            SELECT
                dfd.document_id AS DocumentId,
                dfd.application_id AS ApplicationId,
                dfd.document_type_id AS DocumentTypeId,
                COALESCE(doc_type.document_type_name, '') AS DocumentTypeName,
                dfd.original_file_name AS OriginalFileName,
                dfd.storage_path AS StoragePath,
                dfd.file_size_bytes AS FileSizeBytes,
                dfd.uploaded_on AS UploadedOn,
                dfd.uploaded_by AS UploadedBy
            FROM document_uploads_fee_details dfd
            LEFT JOIN document_type doc_type ON doc_type.document_type_id = dfd.document_type_id
            WHERE dfd.application_id = @ApplicationId;

            SELECT
                fd.application_id AS ApplicationId,
                fd.total_members AS TotalMembers,
                fd.share_capital AS ShareCapital,
                fd.estimated_registration_fee AS EstimatedRegistrationFee,
                fd.calculated_registration_fee AS CalculatedRegistrationFee,
                fd.calculated_on AS CalculatedOn,
                fd.calculated_by AS CalculatedBy
            FROM fees_details fd
            WHERE fd.application_id = @ApplicationId;

            SELECT
                h.action_comments AS LatestReturnRemarks
            FROM application_workflow_history h
            JOIN application_workflow_status_master ts ON ts.status_id = h.to_status_id
            WHERE h.application_id = @ApplicationId
              AND ts.status_code = @ReturnedStatus
            ORDER BY h.created_on DESC
            LIMIT 1;";
        
        // Execute multiple queries to fetch all related data using Dapper's QueryMultipleAsync
        var multi = await connection.QueryMultipleAsync(sql, new
        {
            ApplicationId = applicationId,
            ReturnedStatus = WorkflowStatusCodes.ReturnedApplicant
        });

        // Map the Results from Each SELECT, If no row -> throw error.
        var application = await multi.ReadFirstOrDefaultAsync<ApplicationRegistration>()
            ?? throw new InvalidOperationException($"Application {applicationId} was not found.");

        // If no result -> null (allowed)
        application.SocietyContactDetails = await multi.ReadFirstOrDefaultAsync<SocietyContactDetails>();
        application.Members = (await multi.ReadAsync<MemberDetail>()).ToList();
        application.Documents = (await multi.ReadAsync<DocumentUploadDetail>()).ToList();
        application.FeeDetail = await multi.ReadFirstOrDefaultAsync<FeeDetail>();
        application.LatestReturnRemarks = await multi.ReadFirstOrDefaultAsync<string>();
        if (!string.Equals(application.CurrentStatusCode, WorkflowStatusCodes.ReturnedApplicant, StringComparison.OrdinalIgnoreCase))
        {
            application.LatestReturnRemarks = null;
        }

        // Fetch Society Details if approved/registered
        const string societySql = "SELECT * FROM society_master WHERE application_id = @ApplicationId;";
        var societyDetails = await connection.QueryFirstOrDefaultAsync<RcsPunjabCoperateSociety.Models.Society.SocietyMaster>(societySql, new { ApplicationId = applicationId });
        application.SocietyDetails = societyDetails;

        return application;
    }

    private static DocumentRequirementStatus MapRequirementRow(DocumentRequirementRow row)
    {
        var requirement = new DocumentRequirementStatus
        {
            DocumentTypeId = row.DocumentTypeId,
            DocumentTypeName = row.DocumentTypeName ?? string.Empty,
            Description = row.Description
        };

        if (row.DocumentId.HasValue && row.DocumentId.Value != Guid.Empty)
        {
            requirement.Document = new DocumentUploadDetail
            {
                DocumentId = row.DocumentId.Value,
                ApplicationId = row.ApplicationId ?? Guid.Empty,
                DocumentTypeId = row.UploadedDocumentTypeId ?? row.DocumentTypeId,
                DocumentTypeName = row.DocumentTypeName ?? string.Empty,
                OriginalFileName = row.OriginalFileName ?? string.Empty,
                StoragePath = row.StoragePath ?? string.Empty,
                FileSizeBytes = row.FileSizeBytes ?? 0,
                UploadedOn = row.UploadedOn ?? DateTime.UtcNow,
                UploadedBy = row.UploadedBy ?? Guid.Empty
            };
        }

        return requirement;
    }

    private sealed class DocumentRequirementRow
    {
        public int DocumentTypeId { get; set; }
        public string DocumentTypeName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public Guid? DocumentId { get; set; }
        public Guid? ApplicationId { get; set; }
        public int? UploadedDocumentTypeId { get; set; }
        public string? OriginalFileName { get; set; }
        public string? StoragePath { get; set; }
        public long? FileSizeBytes { get; set; }
        public DateTime? UploadedOn { get; set; }
        public Guid? UploadedBy { get; set; }
    }

    public async Task<int> GetDocumentTypeIdAsync(string documentTypeName, CancellationToken cancellationToken)
    {
        const string sql = "SELECT document_type_id FROM document_type WHERE LOWER(document_type_name) = LOWER(@DocumentTypeName) OR LOWER(description) = LOWER(@DocumentTypeName) LIMIT 1;";
        
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        var id = await connection.ExecuteScalarAsync<int?>(sql, new { DocumentTypeName = documentTypeName });
        
        if (!id.HasValue)
        {
            throw new InvalidOperationException($"Document type '{documentTypeName}' not found.");
        }
        
        return id.Value;
    }

    // ══════════════════════════════════════════════════════════════════════════
    // v2 – 7-Step Registration Methods
    // ══════════════════════════════════════════════════════════════════════════

    public async Task<ApplicationRegistration> UpsertCommonFieldsAsync(
        ApplicationCommonFields commonFields,
        Guid applicantUserId,
        Guid updatedByUserId,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();
        try
        {
            // Ensure application_registration row exists first
            var applicationId = commonFields.ApplicationId == Guid.Empty ? Guid.NewGuid() : commonFields.ApplicationId;
            commonFields.ApplicationId = applicationId;
            var applicationNumber = $"RCS-{DateTime.UtcNow:yyyyMMddHHmmssfff}";

            const string upsertAppSql = @"
                INSERT INTO application_registration (
                    application_id, applicant_user_id, status_id, current_status_code,
                    assigned_role, created_on, created_by, application_number,
                    last_updated_on, last_updated_by)
                VALUES (
                    @ApplicationId, @ApplicantUserId, @StatusId, @CurrentStatusCode,
                    @AssignedRole, NOW(), @CreatedBy, @ApplicationNumber, NOW(), @CreatedBy)
                ON CONFLICT (application_id)
                DO UPDATE SET
                    last_updated_on = NOW(),
                    last_updated_by = EXCLUDED.last_updated_by;";

            await connection.ExecuteAsync(upsertAppSql, new
            {
                ApplicationId = applicationId,
                ApplicantUserId = applicantUserId,
                StatusId = ApplicationStatusConstants.Draft,
                CurrentStatusCode = WorkflowStatusCodes.Draft,
                AssignedRole = WorkflowActorRoles.Applicant,
                CreatedBy = updatedByUserId,
                ApplicationNumber = applicationNumber
            }, transaction);

            const string upsertCommonSql = @"
                INSERT INTO application_common_fields (
                    application_id, cooperative_society_name, local_langauge_society_name, registration_authoritie_id,
                    reference_year, date_registration, registration_number, cooperative_society_type_id, area_of_operation_id,
                    water_body_type_id, sector_of_operation_type, sector_of_operation, functional_status, location_of_head_quarter,
                    state_code, district_code, block_code, gram_panchayat_code, is_coastal, village_code,
                    urban_local_body_type_code, urban_local_body_code, locality_ward_code, pincode, full_address,
                    contact_person, designation, mobile, landline, email, members_of_society,
                    financial_audit, audit_complete_year, category_audit, is_profit_making, annual_turnover,
                    annual_loss, is_dividend_paid, dividend_rate, operation_area_location, bank_type,
                    cooperative_society_bank_id, other_bank, cooperative_id, pacs_id, pan_no, gst_no,
                    how_many_branches, full_time_secretary, mobile_number_of_secretary, alternate_contact_no_for_pacs,
                    created_by, created_on, updated_by, updated_on)
                VALUES (
                    @ApplicationId, @CooperativeSocietyName, @LocalLangaugeSocietyName, @RegistrationAuthoritieId,
                    @ReferenceYear, @DateRegistration, @RegistrationNumber, @CooperativeSocietyTypeId, @AreaOfOperationId,
                    @WaterBodyTypeId, @SectorOfOperationType, @SectorOfOperation, @FunctionalStatus, @LocationOfHeadQuarter,
                    @StateCode, @DistrictCode, @BlockCode, @GramPanchayatCode, @IsCoastal, @VillageCode,
                    @UrbanLocalBodyTypeCode, @UrbanLocalBodyCode, @LocalityWardCode, @Pincode, @FullAddress,
                    @ContactPerson, @Designation, @Mobile, @Landline, @Email, @MembersOfSociety,
                    @FinancialAudit, @AuditCompleteYear, @CategoryAudit, @IsProfitMaking, @AnnualTurnover,
                    @AnnualLoss, @IsDividendPaid, @DividendRate, @OperationAreaLocation, @BankType,
                    @CooperativeSocietyBankId, @OtherBank, @CooperativeId, @PacsId, @PanNo, @GstNo,
                    @HowManyBranches, @FullTimeSecretary, @MobileNumberOfSecretary, @AlternateContactNoForPacs,
                    @UpdatedBy, NOW(), @UpdatedBy, NOW())
                ON CONFLICT (application_id)
                DO UPDATE SET
                    cooperative_society_name = EXCLUDED.cooperative_society_name,
                    local_langauge_society_name = EXCLUDED.local_langauge_society_name,
                    registration_authoritie_id = EXCLUDED.registration_authoritie_id,
                    reference_year = EXCLUDED.reference_year,
                    date_registration = EXCLUDED.date_registration,
                    registration_number = EXCLUDED.registration_number,
                    cooperative_society_type_id = EXCLUDED.cooperative_society_type_id,
                    area_of_operation_id = EXCLUDED.area_of_operation_id,
                    water_body_type_id = EXCLUDED.water_body_type_id,
                    sector_of_operation_type = EXCLUDED.sector_of_operation_type,
                    sector_of_operation = EXCLUDED.sector_of_operation,
                    functional_status = EXCLUDED.functional_status,
                    location_of_head_quarter = EXCLUDED.location_of_head_quarter,
                    state_code = EXCLUDED.state_code,
                    district_code = EXCLUDED.district_code,
                    block_code = EXCLUDED.block_code,
                    gram_panchayat_code = EXCLUDED.gram_panchayat_code,
                    is_coastal = EXCLUDED.is_coastal,
                    village_code = EXCLUDED.village_code,
                    urban_local_body_type_code = EXCLUDED.urban_local_body_type_code,
                    urban_local_body_code = EXCLUDED.urban_local_body_code,
                    locality_ward_code = EXCLUDED.locality_ward_code,
                    pincode = EXCLUDED.pincode,
                    full_address = EXCLUDED.full_address,
                    contact_person = EXCLUDED.contact_person,
                    designation = EXCLUDED.designation,
                    mobile = EXCLUDED.mobile,
                    landline = EXCLUDED.landline,
                    email = EXCLUDED.email,
                    members_of_society = EXCLUDED.members_of_society,
                    financial_audit = EXCLUDED.financial_audit,
                    audit_complete_year = EXCLUDED.audit_complete_year,
                    category_audit = EXCLUDED.category_audit,
                    is_profit_making = EXCLUDED.is_profit_making,
                    annual_turnover = EXCLUDED.annual_turnover,
                    annual_loss = EXCLUDED.annual_loss,
                    is_dividend_paid = EXCLUDED.is_dividend_paid,
                    dividend_rate = EXCLUDED.dividend_rate,
                    operation_area_location = EXCLUDED.operation_area_location,
                    bank_type = EXCLUDED.bank_type,
                    cooperative_society_bank_id = EXCLUDED.cooperative_society_bank_id,
                    other_bank = EXCLUDED.other_bank,
                    cooperative_id = EXCLUDED.cooperative_id,
                    pacs_id = EXCLUDED.pacs_id,
                    pan_no = EXCLUDED.pan_no,
                    gst_no = EXCLUDED.gst_no,
                    how_many_branches = EXCLUDED.how_many_branches,
                    full_time_secretary = EXCLUDED.full_time_secretary,
                    mobile_number_of_secretary = EXCLUDED.mobile_number_of_secretary,
                    alternate_contact_no_for_pacs = EXCLUDED.alternate_contact_no_for_pacs,
                    updated_on = NOW(),
                    updated_by = EXCLUDED.updated_by;";

            await connection.ExecuteAsync(upsertCommonSql, new
            {
                commonFields.ApplicationId,
                commonFields.CooperativeSocietyName,
                commonFields.LocalLangaugeSocietyName,
                commonFields.RegistrationAuthoritieId,
                commonFields.ReferenceYear,
                commonFields.DateRegistration,
                commonFields.RegistrationNumber,
                commonFields.CooperativeSocietyTypeId,
                commonFields.AreaOfOperationId,
                commonFields.WaterBodyTypeId,
                commonFields.SectorOfOperationType,
                commonFields.SectorOfOperation,
                commonFields.FunctionalStatus,
                commonFields.LocationOfHeadQuarter,
                commonFields.StateCode,
                commonFields.DistrictCode,
                commonFields.BlockCode,
                commonFields.GramPanchayatCode,
                commonFields.IsCoastal,
                commonFields.VillageCode,
                commonFields.UrbanLocalBodyTypeCode,
                commonFields.UrbanLocalBodyCode,
                commonFields.LocalityWardCode,
                commonFields.Pincode,
                commonFields.FullAddress,
                commonFields.ContactPerson,
                commonFields.Designation,
                commonFields.Mobile,
                commonFields.Landline,
                commonFields.Email,
                commonFields.MembersOfSociety,
                commonFields.FinancialAudit,
                commonFields.AuditCompleteYear,
                commonFields.CategoryAudit,
                commonFields.IsProfitMaking,
                commonFields.AnnualTurnover,
                commonFields.AnnualLoss,
                commonFields.IsDividendPaid,
                commonFields.DividendRate,
                commonFields.OperationAreaLocation,
                commonFields.BankType,
                commonFields.CooperativeSocietyBankId,
                commonFields.OtherBank,
                commonFields.CooperativeId,
                commonFields.PacsId,
                commonFields.PanNo,
                commonFields.GstNo,
                commonFields.HowManyBranches,
                commonFields.FullTimeSecretary,
                commonFields.MobileNumberOfSecretary,
                commonFields.AlternateContactNoForPacs,
                UpdatedBy = updatedByUserId
            }, transaction);

            transaction.Commit();
            return await GetInternalAsync(connection, applicationId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error upserting common Details for application {ApplicationId}", commonFields.ApplicationId);
            transaction.Rollback();
            throw;
        }
    }

    public async Task<ApplicationRegistration> UpsertSocietyFormDataAsync(
        ApplicationSocietyFormData formData,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO application_society_form_data (
                application_id, society_type_id, society_type_code, form_data, updated_on, updated_by)
            VALUES (
                @ApplicationId, @SocietyTypeId, @SocietyTypeCode, @FormData::jsonb, NOW(), @UpdatedBy)
            ON CONFLICT (application_id)
            DO UPDATE SET
                society_type_id   = EXCLUDED.society_type_id,
                society_type_code = EXCLUDED.society_type_code,
                form_data         = EXCLUDED.form_data,
                updated_on        = NOW(),
                updated_by        = EXCLUDED.updated_by;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        await connection.ExecuteAsync(sql, new
        {
            formData.ApplicationId,
            formData.SocietyTypeId,
            formData.SocietyTypeCode,
            FormData = formData.FormData,
            UpdatedBy = formData.UpdatedBy
        });

        return await GetInternalAsync(connection, formData.ApplicationId, cancellationToken);
    }

    public async Task<ApplicationPaymentLog> SavePaymentAsync(
        ApplicationPaymentLog payment,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO application_payment_log (
                payment_id, application_id, payment_type, amount, payment_status,
                payment_method, gateway, gateway_order_id, initiated_on, initiated_by, remarks)
            VALUES (
                @PaymentId, @ApplicationId, @PaymentType, @Amount, @PaymentStatus,
                @PaymentMethod, @Gateway, @GatewayOrderId, NOW(), @InitiatedBy, @Remarks)
            ON CONFLICT (application_id, payment_type)
            DO UPDATE SET
                amount         = EXCLUDED.amount,
                payment_status = CASE WHEN application_payment_log.payment_status = 'SUCCESS' THEN 'SUCCESS'
                                      ELSE EXCLUDED.payment_status END,
                payment_method = EXCLUDED.payment_method,
                gateway        = EXCLUDED.gateway,
                gateway_order_id = EXCLUDED.gateway_order_id,
                initiated_on   = NOW(),
                initiated_by   = EXCLUDED.initiated_by,
                remarks        = EXCLUDED.remarks
            RETURNING payment_id, application_id, payment_type, amount, payment_status,
                      payment_method, transaction_id, gateway, gateway_order_id,
                      initiated_on, completed_on, initiated_by, remarks;";

        if (payment.PaymentId == Guid.Empty)
            payment.PaymentId = Guid.NewGuid();

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        var result = await connection.QuerySingleAsync<ApplicationPaymentLog>(sql, new
        {
            payment.PaymentId,
            payment.ApplicationId,
            payment.PaymentType,
            payment.Amount,
            payment.PaymentStatus,
            payment.PaymentMethod,
            payment.Gateway,
            payment.GatewayOrderId,
            payment.InitiatedBy,
            payment.Remarks
        });
        return result;
    }

    public async Task<ApplicationPaymentLog?> GetPaymentAsync(
        Guid applicationId,
        string paymentType,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT payment_id AS PaymentId, application_id AS ApplicationId,
                   payment_type AS PaymentType, amount AS Amount,
                   payment_status AS PaymentStatus, payment_method AS PaymentMethod,
                   transaction_id AS TransactionId, gateway AS Gateway,
                   gateway_order_id AS GatewayOrderId, initiated_on AS InitiatedOn,
                   completed_on AS CompletedOn, initiated_by AS InitiatedBy
            FROM application_payment_log
            WHERE application_id = @ApplicationId AND payment_type = @PaymentType
            LIMIT 1;";

        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        return await connection.QueryFirstOrDefaultAsync<ApplicationPaymentLog>(sql, new
        {
            ApplicationId = applicationId,
            PaymentType = paymentType
        });
    }

    public async Task<ApplicationPaymentLog> ConfirmPaymentAsync(
        Guid applicationId,
        string paymentType,
        string transactionId,
        string? gatewayResponse,
        Guid confirmedByUserId,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        using var transaction = connection.BeginTransaction();
        try
        {
            const string confirmSql = @"
                UPDATE application_payment_log
                SET payment_status  = 'SUCCESS',
                    transaction_id  = @TransactionId,
                    gateway_response = @GatewayResponse::jsonb,
                    completed_on    = NOW()
                WHERE application_id = @ApplicationId AND payment_type = @PaymentType
                RETURNING payment_id, application_id, payment_type, amount, payment_status,
                          payment_method, transaction_id, gateway, initiated_on, completed_on, initiated_by;";

            var result = await connection.QuerySingleAsync<ApplicationPaymentLog>(confirmSql, new
            {
                ApplicationId = applicationId,
                PaymentType = paymentType,
                TransactionId = transactionId,
                GatewayResponse = gatewayResponse ?? "{}"
            }, transaction);

            // Cache the paid flag on application_registration for fast lookups
            var paidFlagColumn = paymentType == PaymentTypes.ProcessingFee
                ? "processing_fee_paid = TRUE, processing_fee_tx_id = @TxId"
                : "registration_fee_paid = TRUE, registration_fee_tx_id = @TxId";

            var updateAppSql = $@"
                UPDATE application_registration
                SET {paidFlagColumn}, last_updated_on = NOW(), last_updated_by = @UpdatedBy
                WHERE application_id = @ApplicationId;";

            await connection.ExecuteAsync(updateAppSql, new
            {
                ApplicationId = applicationId,
                TxId = transactionId,
                UpdatedBy = confirmedByUserId
            }, transaction);

            transaction.Commit();
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error confirming {PaymentType} payment for application {ApplicationId}", paymentType, applicationId);
            transaction.Rollback();
            throw;
        }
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

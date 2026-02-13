using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories
{
    public class DisputeMonitoringRepository : IDisputeMonitoringRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<DisputeMonitoringRepository> _logger;

        public DisputeMonitoringRepository(
            IDbConnectionFactory connectionFactory,
            ILogger<DisputeMonitoringRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        public async Task<PaginatedResult<DisputeMonitoringInboxItemDto>> GetInboxCasesAsync(
            List<string>? courtLevels,
            string? status,
            int page,
            int pageSize,
            string? searchTerm,
            CancellationToken cancellationToken)
        {
            var whereClause = @"
                WHERE (@CourtLevels IS NULL OR court_level = ANY(@CourtLevels))
                  AND (@Status IS NULL OR status = @Status)
                  AND (@SearchTerm IS NULL OR 
                       case_number ILIKE '%' || @SearchTerm || '%' OR
                       petitioner_details->>'name' ILIKE '%' || @SearchTerm || '%' OR
                       respondent_details->>'name' ILIKE '%' || @SearchTerm || '%' OR
                       subject ILIKE '%' || @SearchTerm || '%')";

            var countSql = $@"
                SELECT COUNT(*)
                FROM disputes_cases
                {whereClause}";

            var dataSql = $@"
                SELECT 
                    case_id as CaseId,
                    case_number as CaseNumber,
                    subject as Subject,
                    petitioner_details->>'name' as PetitionerName,
                    respondent_details->>'name' as RespondentName,
                    filing_date as FilingDate,
                    status as Status,
                    court_level as CourtLevel
                FROM disputes_cases
                {whereClause}
                ORDER BY filing_date DESC
                OFFSET @Offset LIMIT @PageSize";

            using var connection = _connectionFactory.CreateConnection();
            
            var parameters = new 
            { 
                CourtLevels = courtLevels?.ToArray(), 
                Status = status, 
                SearchTerm = searchTerm,
                Offset = (page - 1) * pageSize,
                PageSize = pageSize
            };

            var totalCount = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));

            var items = await connection.QueryAsync<DisputeMonitoringInboxItemDto>(
                new CommandDefinition(dataSql, parameters, cancellationToken: cancellationToken));
            
            return new PaginatedResult<DisputeMonitoringInboxItemDto>
            {
                Items = items.ToList(),
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize
            };
        }

        public async Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetCauselistAsync(
            List<string>? courtLevels,
            DateTime date,
            CancellationToken cancellationToken)
        {
            var sql = @"
                SELECT 
                    dh.hearing_id as HearingId,
                    dc.case_id as CaseId,
                    dc.case_number as CaseNumber,
                    dc.subject as Subject,
                    dh.hearing_date as HearingDate,
                    dh.hearing_time as HearingTime,
                    dc.petitioner_details->>'name' as PetitionerName,
                    dc.respondent_details->>'name' as RespondentName,
                    dh.status as Status
                FROM disputes_cases dc
                INNER JOIN dispute_hearings dh ON dc.case_id = dh.case_id
                WHERE (@CourtLevels IS NULL OR dc.court_level = ANY(@CourtLevels))
                  AND dh.hearing_date = @Date
                  AND dh.status IN ('SCHEDULED', 'CONDUCTED')
                ORDER BY dh.hearing_time, dc.case_number";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QueryAsync<DisputeCauselistItemDto>(
                new CommandDefinition(sql, new { CourtLevels = courtLevels?.ToArray(), Date = date.Date }, cancellationToken: cancellationToken));
            
            return result.ToList();
        }

        public async Task<IReadOnlyCollection<DisputeCauselistItemDto>> GetUpcomingHearingsAsync(
            List<string>? courtLevels,
            CancellationToken cancellationToken)
        {
            var sql = @"
                SELECT 
                    dh.hearing_id as HearingId,
                    dc.case_id as CaseId,
                    dc.case_number as CaseNumber,
                    dc.subject as Subject,
                    dh.hearing_date as HearingDate,
                    dh.hearing_time as HearingTime,
                    dc.petitioner_details->>'name' as PetitionerName,
                    dc.respondent_details->>'name' as RespondentName,
                    dh.status as Status
                FROM disputes_cases dc
                INNER JOIN dispute_hearings dh ON dc.case_id = dh.case_id
                WHERE (@CourtLevels IS NULL OR dc.court_level = ANY(@CourtLevels))
                  AND dh.status IN ('SCHEDULED')
                ORDER BY dh.hearing_date, dh.hearing_time, dc.case_number";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QueryAsync<DisputeCauselistItemDto>(
                new CommandDefinition(sql, new { CourtLevels = courtLevels?.ToArray() }, cancellationToken: cancellationToken));
            
            return result.ToList();
        }

        public async Task<DisputeDashboardStatisticsDto> GetStatisticsAsync(
            List<string>? courtLevels,
            CancellationToken cancellationToken)
        {
            var sql = @"
                SELECT 
                    COUNT(*) FILTER (WHERE status IN ('FILED', 'HEARING')) as TotalPending,
                    COUNT(*) FILTER (WHERE status = 'DISPOSED') as TotalDisposed,
                    COUNT(*) FILTER (WHERE status = 'FILED') as TotalFiled,
                    (
                        SELECT COUNT(DISTINCT dh.case_id)
                        FROM dispute_hearings dh
                        INNER JOIN disputes_cases dc ON dc.case_id = dh.case_id
                        WHERE (@CourtLevels IS NULL OR dc.court_level = ANY(@CourtLevels))
                          AND dh.hearing_date = CURRENT_DATE
                          AND dh.status IN ('SCHEDULED', 'CONDUCTED')
                    ) as TodaysHearings
                FROM disputes_cases
                WHERE (@CourtLevels IS NULL OR court_level = ANY(@CourtLevels))
                  AND status != 'DELETED'";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QuerySingleAsync<DisputeDashboardStatisticsDto>(
                new CommandDefinition(sql, new { CourtLevels = courtLevels?.ToArray() }, cancellationToken: cancellationToken));
            
            result.CourtLevel = courtLevels == null ? "ALL" : string.Join(", ", courtLevels);
            return result;
        }

        public async Task<IReadOnlyCollection<DisputeOverwatchCourtDto>> GetSubordinateCourtMetricsAsync(
            List<string>? courtLevels,
            CancellationToken cancellationToken)
        {
            // If NULL (superadmin), show all courts
            // If list provided, show those specific courts
            var sql = @"
                SELECT 
                    court_level as CourtLevel,
                    court_level as CourtName,
                    COUNT(*) FILTER (WHERE status IN ('FILED', 'HEARING')) as PendingCases,
                    COUNT(*) FILTER (WHERE status = 'DISPOSED') as DisposedCases,
                    COUNT(*) FILTER (WHERE status = 'FILED' AND filing_date >= CURRENT_DATE - INTERVAL '30 days') as NewFilings
                FROM disputes_cases
                WHERE (@CourtLevels IS NULL OR court_level = ANY(@CourtLevels))
                  AND status != 'DELETED'
                GROUP BY court_level
                ORDER BY court_level";

            using var connection = _connectionFactory.CreateConnection();
            var result = await connection.QueryAsync<DisputeOverwatchCourtDto>(
                new CommandDefinition(sql, new { CourtLevels = courtLevels?.ToArray() }, cancellationToken: cancellationToken));
            
            return result.ToList();
        }

        public async Task<PublicCaseTrackingDto?> GetPublicCaseDetailsAsync(
            string caseNumber,
            CancellationToken cancellationToken)
        {
            // Get case basic details
            var caseSql = @"
                SELECT 
                    case_number as ""CaseNumber"",
                    status as ""Status"",
                    subject as ""Subject"",
                    petitioner_details->>'name' as ""PetitionerName"",
                    respondent_details->>'name' as ""RespondentName"",
                    filing_date as ""FilingDate"",
                    final_order_path as ""FinalOrderPath"",
                    case_id as ""CaseId""
                FROM disputes_cases
                WHERE case_number ILIKE @CaseNumber
                  AND status != 'DELETED'";

            using var connection = _connectionFactory.CreateConnection();
            var caseDetails = await connection.QuerySingleOrDefaultAsync<dynamic>(
                new CommandDefinition(caseSql, new { CaseNumber = caseNumber.Trim() }, cancellationToken: cancellationToken));

            if (caseDetails == null)
            {
                return null;
            }

            // Get hearings (public proceedings only, no internal notes)
            var hearingsSql = @"
                SELECT 
                    hearing_date as HearingDate,
                    proceedings as Proceedings,
                    next_hearing_date as NextHearingDate
                FROM dispute_hearings
                WHERE case_id = @CaseId
                  AND status = 'CONDUCTED'
                  AND proceedings IS NOT NULL
                ORDER BY hearing_date DESC";

            var hearings = await connection.QueryAsync<HearingRecordDto>(
                new CommandDefinition(hearingsSql, new { CaseId = (Guid)caseDetails.CaseId }, cancellationToken: cancellationToken));

            // Get next hearing date
            var nextHearingSql = @"
                SELECT next_hearing_date
                FROM dispute_hearings
                WHERE case_id = @CaseId
                  AND status = 'SCHEDULED'
                  AND hearing_date >= CURRENT_DATE
                ORDER BY hearing_date
                LIMIT 1";

            var nextHearingDate = await connection.QuerySingleOrDefaultAsync<DateTime?>(
                new CommandDefinition(nextHearingSql, new { CaseId = (Guid)caseDetails.CaseId }, cancellationToken: cancellationToken));

            return new PublicCaseTrackingDto
            {
                CaseNumber = caseDetails.CaseNumber,
                Status = caseDetails.Status,
                Subject = caseDetails.Subject ?? string.Empty,
                PetitionerName = caseDetails.PetitionerName ?? string.Empty,
                RespondentName = caseDetails.RespondentName ?? string.Empty,
                FilingDate = caseDetails.FilingDate,
                NextHearingDate = nextHearingDate,
                Hearings = hearings.ToList(),
                FinalOrderPath = caseDetails.FinalOrderPath
            };
        }

        public async Task<List<string>?> GetUserCourtLevelsAsync(
            Guid userId, 
            CancellationToken cancellationToken)
        {
            try
            {
                const string sql = @"
                    SELECT DISTINCT p.permission_key
                    FROM user_roles ur
                    JOIN role_permissions rp ON rp.role_id = ur.role_id
                    JOIN permissions p ON p.id = rp.permission_id
                    WHERE ur.user_id = @UserId
                      AND p.permission_key LIKE 'dispute:access:court_%'";

                using var connection = _connectionFactory.CreateConnection();
                var permissions = await connection.QueryAsync<string>(
                    new CommandDefinition(sql, new { UserId = userId }, cancellationToken: cancellationToken));

                var permissionsList = permissions.ToList();

                // If no court-level permissions found, user is superadmin (sees ALL)
                if (permissionsList.Count == 0)
                {
                    _logger.LogInformation($"User {userId} has no court level restrictions. Granting access to all cases (superadmin).");
                    return null; // NULL = see all cases
                }

                // Map permissions to court levels
                var courtLevels = new List<string>();
                
                foreach (var permission in permissionsList)
                {
                    // Extract court level from permission key: dispute:access:court_ar -> AR
                    var courtLevel = permission.Replace("dispute:access:court_", "").ToUpper();
                    if (!string.IsNullOrEmpty(courtLevel))
                    {
                        courtLevels.Add(courtLevel);
                    }
                }

                if (courtLevels.Count == 0)
                {
                    _logger.LogWarning($"User {userId} has court permissions but no valid court levels extracted. Denying access.");
                    return new List<string>(); // Empty list = no access
                }

                _logger.LogInformation($"User {userId} has access to court levels: {string.Join(", ", courtLevels)}");
                return courtLevels;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving court levels from user role permissions. Denying access.");
                return new List<string>(); // Empty list = no access
            }
        }

        public async Task<DisputeHearingDto> CreateHearingAsync(
            CreateHearingDto hearing,
            CancellationToken cancellationToken)
        {
            var sql = @"
                INSERT INTO dispute_hearings (
                    case_id,
                    hearing_date,
                    hearing_time,
                    status,
                    created_by
                ) VALUES (
                    @CaseId,
                    @HearingDate,
                    @HearingTime::time,
                    'SCHEDULED',
                    @CreatedBy
                ) RETURNING *";

            var queryParams = new
            {
                hearing.CaseId,
                hearing.HearingDate,
                hearing.HearingTime,
                hearing.CreatedBy
            };

            using var connection = _connectionFactory.CreateConnection();
            var createdHearing = await connection.QuerySingleAsync<DisputeHearingDto>(
                new CommandDefinition(sql, queryParams, cancellationToken: cancellationToken));

            // Update case status to HEARING when first hearing is created
            var updateCaseSql = @"
                UPDATE disputes_cases
                SET status = 'HEARING'
                WHERE case_id = @CaseId";

            await connection.ExecuteAsync(
                new CommandDefinition(updateCaseSql, new { CaseId = hearing.CaseId }, cancellationToken: cancellationToken));

            return createdHearing;
        }

        public async Task<DisputeHearingDto> UpdateHearingAsync(
            UpdateHearingDto hearing,
            CancellationToken cancellationToken)
        {
            var sql = @"
                UPDATE dispute_hearings
                SET status = COALESCE(@Status, status),
                    proceedings = COALESCE(@Proceedings, proceedings),
                    internal_notes = COALESCE(@InternalNotes, internal_notes),
                    next_hearing_date = COALESCE(@NextHearingDate, next_hearing_date),
                    next_hearing_time = COALESCE(@NextHearingTime::time, next_hearing_time),
                    parties_attended = COALESCE(@PartiesAttended, parties_attended),
                    is_final_hearing = @IsFinalHearing,
                    updated_on = NOW()
                WHERE hearing_id = @HearingId
                RETURNING *";

            // Map DTO to query parameters
            // Handle JSON serialization for PartiesAttended if it's not null
            string? partiesAttendedJson = hearing.PartiesAttended != null 
                ? JsonSerializer.Serialize(hearing.PartiesAttended) 
                : null;

            var queryParams = new
            {
                hearing.HearingId,
                hearing.Status,
                hearing.Proceedings,
                hearing.InternalNotes,
                hearing.NextHearingDate,
                hearing.NextHearingTime, // Passed as string, cast to time in SQL
                PartiesAttended = partiesAttendedJson, // Serialized JSON string
                hearing.IsFinalHearing
            };
            
            using var connection = _connectionFactory.CreateConnection();
            var updatedHearing = await connection.QuerySingleAsync<DisputeHearingDto>(
                new CommandDefinition(sql, queryParams, cancellationToken: cancellationToken));

            // Update case status if hearing is disposed OR it's a final hearing
            if (hearing.Status == "DISPOSED" || hearing.IsFinalHearing)
            {
                var updateCaseSql = @"
                    UPDATE disputes_cases
                    SET status = 'DISPOSED'
                    WHERE case_id = @CaseId";

                await connection.ExecuteAsync(
                    new CommandDefinition(updateCaseSql, new { CaseId = updatedHearing.CaseId }, cancellationToken: cancellationToken));
            }   

            return updatedHearing;
        }

        public async Task<DisputeHearingDto?> GetHearingByIdAsync(
            Guid hearingId,
            CancellationToken cancellationToken)
        {
            var sql = @"
                SELECT 
                    hearing_id as HearingId,
                    case_id as CaseId,
                    hearing_date as HearingDate,
                    hearing_time as HearingTime,
                    status as Status,
                    proceedings as Proceedings,
                    internal_notes as InternalNotes,
                    next_hearing_date as NextHearingDate,
                    parties_attended as PartiesAttended,
                    is_final_hearing as IsFinalHearing,
                    created_on as CreatedOn
                FROM dispute_hearings
                WHERE hearing_id = @HearingId";

            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<DisputeHearingDto>(
                new CommandDefinition(sql, new { HearingId = hearingId }, cancellationToken: cancellationToken));
        }

        public async Task<List<DisputeHearingDto>> GetHearingsByCaseIdAsync(Guid caseId, CancellationToken cancellationToken)
        {
            try
            {
                const string sql = @"
                    SELECT 
                        h.hearing_id as HearingId,
                        h.case_id as CaseId,
                        h.hearing_date as HearingDate,
                        h.hearing_time as HearingTime,
                        h.proceedings as Proceedings,
                        h.internal_notes as InternalNotes,
                        h.next_hearing_date as NextHearingDate,
                        h.parties_attended as PartiesAttended,
                        h.is_final_hearing as IsFinalHearing,
                        h.status as Status,
                        h.conducted_by as ConductedBy,
                        h.created_on as CreatedOn
                    FROM dispute_hearings h
                    WHERE h.case_id = @CaseId
                    ORDER BY h.hearing_date DESC, h.created_on DESC";

                using var connection = _connectionFactory.CreateConnection();
                var hearings = await connection.QueryAsync<DisputeHearingDto>(
                    new CommandDefinition(sql, new { CaseId = caseId }, cancellationToken: cancellationToken));

                return hearings.ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching hearings by case id");
                throw;
            }
        }

        public async Task<bool> AcceptCaseAsync(
            Guid caseId,
            Guid userId,
            DateTime firstHearingDate,
            TimeSpan? firstHearingTime,
            CancellationToken cancellationToken)
        {
            using var connection = _connectionFactory.CreateConnection();
            
            // Start a transaction for atomic operations
            connection.Open();
            using var transaction = connection.BeginTransaction();
            
            try
            {
                // Update case status to HEARING
                var updateCaseSql = @"
                    UPDATE disputes_cases
                    SET status = 'HEARING',
                        updated_on = NOW()
                    WHERE case_id = @CaseId";
                
                await connection.ExecuteAsync(
                    new CommandDefinition(updateCaseSql, new { CaseId = caseId }, transaction, cancellationToken: cancellationToken));
                
                // Create first hearing
                var createHearingSql = @"
                    INSERT INTO dispute_hearings (
                        case_id,
                        hearing_date,
                        hearing_time,
                        status,
                        created_by
                    ) VALUES (
                        @CaseId,
                        @HearingDate,
                        @HearingTime,
                        'SCHEDULED',
                        @CreatedBy
                    )";
                
                await connection.ExecuteAsync(
                    new CommandDefinition(
                        createHearingSql,
                        new 
                        { 
                            CaseId = caseId, 
                            HearingDate = firstHearingDate, 
                            HearingTime = firstHearingTime,
                            CreatedBy = userId
                        },
                        transaction,
                        cancellationToken: cancellationToken));
                
                transaction.Commit();
                return true;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                _logger.LogError(ex, "Error accepting case {CaseId}", caseId);
                throw;
            }
        }

        public async Task<bool> SubmitFinalOrderAsync(
            Guid hearingId,
            FinalOrderDto dto,
            Guid userId,
            string? orderFilePath,
            CancellationToken cancellationToken)
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            
            try
            {
                // Update hearing with final order details
                var updateHearingSql = @"
                    UPDATE dispute_hearings
                    SET status = 'DISPOSED',
                        is_final_hearing = true,
                        proceedings = @Proceedings,
                        updated_on = NOW()
                    WHERE hearing_id = @HearingId
                    RETURNING case_id";
                
                var caseId = await connection.ExecuteScalarAsync<Guid>(
                    new CommandDefinition(
                        updateHearingSql,
                        new { HearingId = hearingId, Proceedings = dto.OrderText },
                        transaction,
                        cancellationToken: cancellationToken));
                
                // Update case status to DISPOSED and save final order path
                var updateCaseSql = @"
                    UPDATE disputes_cases
                    SET status = 'DISPOSED',
                        final_order_path = @OrderFilePath,
                        updated_on = NOW()
                    WHERE case_id = @CaseId";
                
                await connection.ExecuteAsync(
                    new CommandDefinition(
                        updateCaseSql,
                        new { CaseId = caseId, OrderFilePath = orderFilePath },
                        transaction,
                        cancellationToken: cancellationToken));
                
                transaction.Commit();
                return true;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                _logger.LogError(ex, "Error submitting final order for hearing {HearingId}", hearingId);
                throw;
            }
        }

        public async Task LogHearingActionAsync(
            string action,
            Guid? hearingId,
            Guid? caseId,
            Guid userId,
            string? additionalInfo,
            CancellationToken cancellationToken)
        {
            try
            {
                var sql = @"
                    INSERT INTO hearing_audit_log (
                        action,
                        hearing_id,
                        case_id,
                        user_id,
                        additional_info,
                        created_at
                    ) VALUES (
                        @Action,
                        @HearingId,
                        @CaseId,
                        @UserId,
                        @AdditionalInfo,
                        NOW()
                    )";
                
                using var connection = _connectionFactory.CreateConnection();
                await connection.ExecuteAsync(
                    new CommandDefinition(
                        sql,
                        new 
                        { 
                            Action = action, 
                            HearingId = hearingId, 
                            CaseId = caseId, 
                            UserId = userId, 
                            AdditionalInfo = additionalInfo 
                        },
                        cancellationToken: cancellationToken));
            }
            catch (Exception ex)
            {
                //Log but don't throw - audit logging should not break the main flow
                _logger.LogError(ex, "Error logging hearing action: {Action}", action);
            }
        }

        public async Task<bool> UpdateAttendanceAsync(
            Guid hearingId,
            UpdateAttendanceDto dto,
            Guid userId,
            CancellationToken cancellationToken)
        {
            try
            {
                var sql = @"
                    UPDATE dispute_hearings
                    SET parties_attended = @PartiesAttended,
                        updated_on = NOW()
                    WHERE hearing_id = @HearingId";

                using var connection = _connectionFactory.CreateConnection();
                var rowsAffected = await connection.ExecuteAsync(
                    new CommandDefinition(
                        sql,
                        new 
                        { 
                            HearingId = hearingId, 
                            PartiesAttended = dto.PartiesAttended 
                        },
                        cancellationToken: cancellationToken));

                // Log the action
                await LogHearingActionAsync(
                    "UPDATE_ATTENDANCE",
                    hearingId,
                    null,
                    userId,
                    $"Petitioner: {dto.PetitionerAttended}, Respondent: {dto.RespondentAttended}",
                    cancellationToken);

                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating attendance for hearing {HearingId}", hearingId);
                throw;
            }
        }

        public async Task<bool> UpdateProceedingsAsync(
            Guid hearingId,
            UpdateProceedingsDto dto,
            Guid userId,
            CancellationToken cancellationToken)
        {
            try
            {
                var sql = @"
                    UPDATE dispute_hearings
                    SET proceedings = @Proceedings,
                        internal_notes = COALESCE(@InternalNotes, internal_notes),
                        status = 'CONDUCTED',
                        updated_on = NOW()
                    WHERE hearing_id = @HearingId";

                using var connection = _connectionFactory.CreateConnection();
                var rowsAffected = await connection.ExecuteAsync(
                    new CommandDefinition(
                        sql,
                        new 
                        { 
                            HearingId = hearingId, 
                            Proceedings = dto.Proceedings,
                            InternalNotes = dto.InternalNotes
                        },
                        cancellationToken: cancellationToken));

                // Log the action
                await LogHearingActionAsync(
                    "UPDATE_PROCEEDINGS",
                    hearingId,
                    null,
                    userId,
                    "Proceedings recorded per Rule 55",
                    cancellationToken);

                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating proceedings for hearing {HearingId}", hearingId);
                throw;
            }
        }

        public async Task<bool> SetNextHearingDateAsync(
            Guid hearingId,
            SetNextHearingDto dto,
            Guid userId,
            CancellationToken cancellationToken)
        {
            try
            {
                var sql = @"
                    UPDATE dispute_hearings
                    SET next_hearing_date = @NextHearingDate,
                        next_hearing_time = @NextHearingTime,
                        updated_on = NOW()
                    WHERE hearing_id = @HearingId";

                using var connection = _connectionFactory.CreateConnection();
                var rowsAffected = await connection.ExecuteAsync(
                    new CommandDefinition(
                        sql,
                        new 
                        { 
                            HearingId = hearingId, 
                            NextHearingDate = dto.NextHearingDate,
                            NextHearingTime = dto.NextHearingTime
                        },
                        cancellationToken: cancellationToken));

                // Log the action
                await LogHearingActionAsync(
                    "SET_NEXT_HEARING",
                    hearingId,
                    null,
                    userId,
                    $"Next hearing: {dto.NextHearingDate:yyyy-MM-dd}",
                    cancellationToken);

                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting next hearing date for {HearingId}", hearingId);
                throw;
            }
        }

        public async Task<bool> ProceedExParteAsync(
            Guid hearingId,
            Guid userId,
            CancellationToken cancellationToken)
        {
            try
            {
                var sql = @"
                    UPDATE dispute_hearings
                    SET is_ex_parte = true,
                        status = 'CONDUCTED',
                        updated_on = NOW()
                    WHERE hearing_id = @HearingId";

                using var connection = _connectionFactory.CreateConnection();
                var rowsAffected = await connection.ExecuteAsync(
                    new CommandDefinition(
                        sql,
                        new { HearingId = hearingId },
                        cancellationToken: cancellationToken));

                // Log the action
                await LogHearingActionAsync(
                    "PROCEED_EX_PARTE",
                    hearingId,
                    null,
                    userId,
                    "Proceeded ex-parte per Rule 55 (party absent after being duly summoned)",
                    cancellationToken);

                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error proceeding ex-parte for hearing {HearingId}", hearingId);
                throw;
            }
        }

        public async Task<bool> SubmitFinalOrderWithFileAsync(
            Guid hearingId,
            FinalOrderSubmissionDto dto,
            Guid userId,
            CancellationToken cancellationToken)
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();

            try
            {
                // Save uploaded PDF if provided
                string? orderFilePath = null;
                if (dto.OrderPdfFile != null)
                {
                    var uploadsFolder = Path.Combine("uploads", "final-orders");
                    Directory.CreateDirectory(uploadsFolder);
                    
                    var fileName = $"{hearingId}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
                    orderFilePath = Path.Combine(uploadsFolder, fileName);
                    
                    using var fileStream = new FileStream(orderFilePath, FileMode.Create);
                    await dto.OrderPdfFile.CopyToAsync(fileStream, cancellationToken);
                }

                // Update hearing with final order
                var updateHearingSql = @"
                    UPDATE dispute_hearings
                    SET status = 'DISPOSED',
                        is_final_hearing = true,
                        proceedings = @OrderText,
                        updated_on = NOW()
                    WHERE hearing_id = @HearingId
                    RETURNING case_id";

                var caseId = await connection.ExecuteScalarAsync<Guid>(
                    new CommandDefinition(
                        updateHearingSql,
                        new { HearingId = hearingId, OrderText = dto.OrderText },
                        transaction,
                        cancellationToken: cancellationToken));

                // Update case status to DISPOSED
                var updateCaseSql = @"
                    UPDATE disputes_cases
                    SET status = 'DISPOSED',
                        final_order_path = @OrderFilePath,
                        updated_on = NOW()
                    WHERE case_id = @CaseId";

                await connection.ExecuteAsync(
                    new CommandDefinition(
                        updateCaseSql,
                        new { CaseId = caseId, OrderFilePath = orderFilePath },
                        transaction,
                        cancellationToken: cancellationToken));

                // Log the action
                await LogHearingActionAsync(
                    "SUBMIT_FINAL_ORDER",
                    hearingId,
                    caseId,
                    userId,
                    "Final order submitted, case disposed",
                    cancellationToken);

                transaction.Commit();
                return true;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                _logger.LogError(ex, "Error submitting final order for hearing {HearingId}", hearingId);
                throw;
            }
        }

        public async Task<DisputeCaseDetailsResponseDto?> GetCaseDetailsAsync(
            Guid caseId,
            CancellationToken cancellationToken)
        {
            using var connection = _connectionFactory.CreateConnection();
            
            // Query to get case details, hearings, and documents in a single database call
            var sql = @"
                -- Get case details
                SELECT 
                    case_id AS CaseId,
                    case_number AS CaseNumber,
                    status AS Status,
                    court_level AS CourtLevel,
                    dispute_category AS DisputeCategory,
                    dispute_type AS DisputeType,
                    subject AS Subject,
                    description_of_dispute AS DescriptionOfDispute,
                    cause_of_action AS CauseOfAction,
                    relief_claimed AS ReliefClaimed,
                    is_verified AS IsVerified,
                    petitioner_details AS PetitionerDetails,
                    respondent_details AS RespondentDetails,
                    filing_date AS FilingDate,
                    created_on AS CreatedOn,
                    updated_on AS UpdatedOn
                FROM disputes_cases
                WHERE case_id = @CaseId;

                -- Get all hearings for this case
                SELECT 
                    hearing_id AS HearingId,
                    hearing_date AS HearingDate,
                    hearing_time AS HearingTime,
                    status AS Status,
                    proceedings AS Proceedings,
                    parties_attended AS PartiesAttended,
                    next_hearing_date AS NextHearingDate,
                    is_final_hearing AS IsFinalHearing,
                    created_on AS CreatedOn
                FROM dispute_hearings
                WHERE case_id = @CaseId
                ORDER BY hearing_date DESC, created_on DESC;

                -- Get all documents for this case
                SELECT 
                    document_id AS DocumentId,
                    document_type_id AS DocumentTypeId,
                    original_file_name AS OriginalFileName,
                    file_size_bytes AS FileSizeBytes,
                    uploaded_on AS UploadedOn
                FROM dispute_documents
                WHERE case_id = @CaseId
                ORDER BY uploaded_on DESC;";

            using var multi = await connection.QueryMultipleAsync(sql, new { CaseId = caseId });

            var caseDetails = await multi.ReadFirstOrDefaultAsync<DisputeCaseDetailsResponseDto>();
            if (caseDetails == null)
            {
                return null;
            }

            // Parse JSON fields for parties
            if (caseDetails.PetitionerDetails is string petitionerJson && !string.IsNullOrEmpty(petitionerJson))
            {
                caseDetails.PetitionerDetails = JsonSerializer.Deserialize<object>(petitionerJson) ?? new();
            }
            if (caseDetails.RespondentDetails is string respondentJson && !string.IsNullOrEmpty(respondentJson))
            {
                caseDetails.RespondentDetails = JsonSerializer.Deserialize<object>(respondentJson) ?? new();
            }

            caseDetails.Hearings = (await multi.ReadAsync<HearingDetailsDto>()).ToList();
            caseDetails.Documents = (await multi.ReadAsync<DocumentDetailsDto>()).ToList();

            return caseDetails;
        }
    }
}

using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using System.Text.Json;
using Microsoft.Extensions.Options; 
using RcsPunjabCoperateSociety.Configurations;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditReportService : IAuditReportService
    {
        private readonly IAuditReportRepository _repo;
        private readonly IAuditCalendarRepository _calendarRepo;
        private readonly IWorkflowCasesRepository _workflowRepo;
        private readonly string _documentsRoot;
        private const string AuditDocumentsFolder = "audit_attachments";

        public AuditReportService(IAuditReportRepository repo, IAuditCalendarRepository calendarRepo, IOptions<FileStorageOptions> fileStorageOptions, IWorkflowCasesRepository workflowRepo)
        {
            _repo = repo;
            _calendarRepo = calendarRepo;
            _workflowRepo = workflowRepo;

            var configured = fileStorageOptions?.Value?.DocumentsRoot;
            if (string.IsNullOrWhiteSpace(configured))
            {
                configured = Path.Combine("uploads", "documents");
            }
            _documentsRoot = Path.IsPathRooted(configured)
                ? configured
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configured));
        }

        public async Task SaveFinancialsAsync(AuditFinancialsUpdateDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty)
            {
                throw new ArgumentException("Audit ID cannot be empty.");
            }
            await _repo.InsertFinancialsAsync(dto, cancellationToken);
        }

        public async Task SaveLoansAsync(AuditLoansUpdateDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty) 
                throw new ArgumentException("Audit ID is required.");

            await _repo.InsertLoansAsync(dto, cancellationToken);
        }

        public async Task SaveChecklistAsync(AuditChecklistUpdateDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty) throw new ArgumentException("Audit ID is required.");
            await _repo.InsertChecklistAsync(dto, cancellationToken);
        }

        public async Task SaveGeneralObservationsAsync(AuditGeneralUpdateDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty) throw new ArgumentException("Audit ID is required.");
            await _repo.InsertGeneralObservationsAsync(dto, cancellationToken);
        }

        public async Task SaveQuestionnaireAsync(AuditQuestionnaireSubmitDto dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty) 
                throw new ArgumentException("Audit ID is required.");

            if (dto.Answers == null || !dto.Answers.Any()) 
                return; 

            var societyTypeId = await _repo.GetSocietyTypeIdAsync(dto.AuditId, cancellationToken);

            var reportId = await _repo.GetAuditReportIdAsync(dto.AuditId, cancellationToken);

            await _repo.InsertQuestionnaireAnswersAsync(dto, societyTypeId, reportId, cancellationToken);
        }

        public async Task SaveAuditParasAsync(SaveAuditParasRequest dto, CancellationToken cancellationToken)
        {
            if (dto.AuditId == Guid.Empty) 
                throw new ArgumentException("Audit ID is required.");

            var societyTypeId = await _repo.GetSocietyTypeIdAsync(dto.AuditId, cancellationToken);
            var reportId = await _repo.GetAuditReportIdAsync(dto.AuditId, cancellationToken);

            await _repo.SaveAuditParasAsync(reportId, societyTypeId, dto.Paras, cancellationToken);
        }

        public async Task SaveAttachmentsAsync(Guid auditId, Guid userId, string metadataJson, List<IFormFile> files, string? status, CancellationToken cancellationToken)
        {
            string normalizedStatus = string.IsNullOrWhiteSpace(status) ? "DRAFT" : status.ToUpper();

            var societyTypeId = await _repo.GetSocietyTypeIdAsync(auditId, cancellationToken);
            var reportId = await _repo.GetAuditReportIdAsync(auditId, cancellationToken);
            
            var metaList = JsonSerializer.Deserialize<List<AuditAttachmentDto>>(metadataJson, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var existingDocs = await _repo.GetAttachmentsAsync(reportId, cancellationToken);
            foreach (var doc in existingDocs)
            {
                var path = GetAbsolutePath(doc.FileUrl);
                if (File.Exists(path)) File.Delete(path);
            }
            await _repo.DeleteAllAttachmentsAsync(reportId, cancellationToken); 

            for (int i = 0; i < files.Count; i++)
            {
                var file = files[i];
                var meta = metaList[i]; 

                var sanitizedName = SanitizeFileName(file.FileName);
                var resolvedDocumentId = Guid.NewGuid();
                var extension = Path.GetExtension(sanitizedName);
                var savedFileName = $"ATT_{resolvedDocumentId}{extension}";
                
                var relativeFolder = Path.Combine(AuditDocumentsFolder, reportId.ToString());
                var relativePath = Path.Combine(relativeFolder, savedFileName);
                var absolutePath = GetAbsolutePath(relativePath);

                Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
                await using (var stream = new FileStream(absolutePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream, cancellationToken);
                }

                await _repo.InsertAuditDocumentAsync(
                    societyTypeId, 
                    reportId, 
                    meta.AttachmentType, 
                    meta.AttachmentTitle, 
                    meta.AttachmentDescription, 
                    sanitizedName, 
                    relativePath, 
                    normalizedStatus, 
                    cancellationToken
                );
            }

            if (normalizedStatus == "SUBMITTED")
            {
                string fromStatusId = "AR_DRAFT"; 
                string toStatusId = "AR_PENDING_SR_AUDITOR"; 
                string actionLabel = "Audit Report Submitted";
                
                await _workflowRepo.RecordWorkflowHistoryAsync(
                    reportId, 
                    fromStatusId, 
                    toStatusId, 
                    userId, 
                    actionLabel, 
                    "AUDIT_REPORT"
                );
            }
        }

        public async Task<IEnumerable<AuditQuestionnaireResponseDto>> GetQuestionnaireAsync(Guid auditId, CancellationToken cancellationToken)
        {
            if (auditId == Guid.Empty) throw new ArgumentException("Audit ID is required.");
            return await _repo.GetQuestionnaireWithAnswersAsync(auditId, cancellationToken);
        }

        public async Task<AuditReportMasterDto?> GetAuditReportAsync(Guid auditId, CancellationToken cancellationToken)
        {
            if (auditId == Guid.Empty) 
                throw new ArgumentException("Audit ID is required.");

            return await _repo.GetAuditReportAsync(auditId, cancellationToken);
        }

        public async Task<PagedResult<AuditQuestionnaireResponseDto>> GetQuestionnairePagedAsync(Guid auditId, int pageNumber, int pageSize, CancellationToken cancellationToken)
        {
            var result = await _repo.GetQuestionnairePagedAsync(auditId, pageNumber, pageSize, cancellationToken);

            return new PagedResult<AuditQuestionnaireResponseDto>
            {
                Items = result.Data.ToList(),
                TotalCount = result.TotalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        public async Task<List<AuditParaItemDto>> GetAuditParasAsync(Guid auditId, CancellationToken cancellationToken)
        {
            var reportId = await _repo.GetAuditReportIdAsync(auditId, cancellationToken);
            return await _repo.GetAuditParasAsync(reportId, cancellationToken);
        }

        public async Task<List<AuditAttachmentDto>> GetAttachmentsAsync(Guid auditId, CancellationToken cancellationToken)
        {
            var reportId = await _repo.GetAuditReportIdAsync(auditId, cancellationToken);
            return await _repo.GetAttachmentsAsync(reportId, cancellationToken);
        }

        public async Task<(byte[] FileData, string ContentType, string FileName)> GetAttachmentFileAsync(Guid documentId, CancellationToken cancellationToken)
        {
            var doc = await _repo.GetAttachmentByIdAsync(documentId, cancellationToken);
            if (doc == null) throw new FileNotFoundException("Document record not found.");

            var absolutePath = GetAbsolutePath(doc.FileUrl);

            if (!File.Exists(absolutePath)) 
                throw new FileNotFoundException("Physical file not found on server.");

            var bytes = await File.ReadAllBytesAsync(absolutePath, cancellationToken);
            
            var contentType = "application/octet-stream";
            var ext = Path.GetExtension(doc.FileName).ToLower();
            if (ext == ".pdf") contentType = "application/pdf";
            else if (ext == ".jpg" || ext == ".jpeg") contentType = "image/jpeg";
            else if (ext == ".png") contentType = "image/png";

            return (bytes, contentType, doc.FileName);
        }

        private string GetAbsolutePath(string relativePath)
        {
            var normalized = relativePath.Replace('\\', '/').TrimStart('/');
            var sanitized = normalized.Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(_documentsRoot, sanitized);
        }

        private static string SanitizeFileName(string fileName)
        {
            var sanitized = Path.GetFileName(string.IsNullOrWhiteSpace(fileName) ? $"audit_doc_{DateTime.UtcNow.Ticks}" : fileName);
            foreach (var invalidChar in Path.GetInvalidFileNameChars())
            {
                sanitized = sanitized.Replace(invalidChar, '_');
            }
            return sanitized;
        }

    }
}

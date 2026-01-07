using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using System.Text.Json;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditReportService : IAuditReportService
    {
        private readonly IAuditReportRepository _repo;
        private readonly IAuditCalendarRepository _calendarRepo;

        public AuditReportService(IAuditReportRepository repo, IAuditCalendarRepository calendarRepo)
        {
            _repo = repo;
            _calendarRepo = calendarRepo;
        }

        public async Task<long> SaveDraftAsync(AuditReportCreateDto dto)
        {
            // Validate Calendar Status
            var calendarStatus = await _calendarRepo.GetStatusAsync(dto.CalendarId);
            if (calendarStatus != CalendarStatus.APPROVED)
            {
                throw new Exception($"Cannot start audit. Calendar status is {calendarStatus}, but must be APPROVED.");
            }

            var report = new AuditReport
            {
                CalendarId = dto.CalendarId,
                ReportType = dto.ReportType == "" ? "NORMAL" : dto.ReportType,
                NormalAuditType = dto.NormalAuditType,
                SpecialAuditType = dto.SpecialAuditType,
                ReportContentStructured = dto.ReportContentStructured.HasValue
                    ? JsonSerializer.Serialize(dto.ReportContentStructured.Value)
                    : null,

                ReportContentFreeText = dto.ReportContentFreeText,
                CreatedBy = dto.UsedID,
                Status = dto.StatusValue == 0 ? AuditConstants.DRAFT : AuditConstants.PENDING,
            };

            var reportId = await _repo.CreateAsync(report);

            if (dto.Paras?.Any() == true)
            {
                var paras = dto.Paras.Select(p => new AuditPara
                {
                    ReportId = reportId,
                    ParaNumber = p.ParaNumber,
                    ParaDescription = p.ParaDescription,
                    AmountInvolved = p.AmountInvolved
                }).ToList();

                await _repo.InsertParasAsync(reportId, paras);
            }

            return reportId;
        }


        public async Task SubmitAsync(long reportId)
        {
            await _repo.UpdateStatusAsync(reportId, AuditConstants.PENDING);
        }

        public async Task ApprovedAsync(long reportId)
        {
            await _repo.ApprovedStatusAsync(reportId, AuditConstants.COMPLETED);
        }

        public async Task UpdateDraftAsync(AuditReportUpdateDto dto)
        {
            var report = await _repo.GetByIdAsync(dto.ReportId);

            if (report == null)
                throw new Exception("Report not found");

            if (report.Status != AuditConstants.DRAFT)
                throw new Exception("Only draft reports can be updated");

            // Update report fields
            report.ReportType = dto.ReportType;
            report.NormalAuditType = dto.NormalAuditType;
            report.SpecialAuditType = dto.SpecialAuditType;
            report.ReportContentStructured = dto.ReportContentStructured;
            report.ReportContentFreeText = dto.ReportContentFreeText;

            await _repo.UpdateAsync(report);

            // Replace paras
            await _repo.DeleteParasByReportIdAsync(dto.ReportId, dto.Status);

            if (dto.Paras?.Any() == true)
            {
                var paras = dto.Paras.Select(p => new AuditPara
                {
                    ParaNumber = p.ParaNumber,
                    ParaDescription = p.ParaDescription,
                    AmountInvolved = p.AmountInvolved
                }).ToList();

                await _repo.InsertParasAsync(dto.ReportId, paras);
            }
        }

        public async Task DeleteDraftAsync(AuditReportDeleteDto dto)
        {
            var report = await _repo.GetByIdAsync(dto.ReportId);

            if (report == null)
                throw new Exception("Report not found");

            if (report.Status != AuditConstants.DRAFT)
                throw new Exception("Only draft reports can be deleted");

            if (report.CreatedBy != dto.UsedID)
                throw new Exception("Unauthorized delete");

            await _repo.DeleteAsync(dto.ReportId,dto.Status);
        }
        public async Task<PagedResult<AuditReport>> GetList(long? reportId, string? Status, int pageNumber, int pageSize)
        {
            var items = (await _repo.GetAuditReportList(reportId, Status, pageNumber, pageSize))?.ToList() ?? new List<AuditReport>();

            var totalCount = items.Count;

            return new PagedResult<AuditReport>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

    }
}

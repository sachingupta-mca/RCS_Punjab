using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditReportVerificationWorkflowService: IAuditReportVerificationService
    {
        private readonly IAuditReportVerificationRepository _repo;
        private readonly IAuditReportRepository _reportRepo;
        private readonly IAuditCalendarRepository _calendarRepo;
        private readonly ICommitteeService _committeeService;
        private readonly IAuditFeeService _feeService;
        private readonly IAuditNotificationService _notificationService;

        public AuditReportVerificationWorkflowService(
            IAuditReportVerificationRepository repo, 
            IAuditReportRepository reportRepo,
            IAuditCalendarRepository calendarRepo,
            ICommitteeService committeeService,
            IAuditFeeService feeService,
            IAuditNotificationService notificationService)
        {
            _repo = repo;
            _reportRepo = reportRepo;
            _calendarRepo = calendarRepo;
            _committeeService = committeeService;
            _feeService = feeService;
            _notificationService = notificationService;
        }

        // public async Task ApprovedAsync(long reportId)
        // {
        //     // 1. Mark report as COMPLETED
        //     await _repo.ApprovedStatusAsync(reportId, AuditConstants.COMPLETED);

        //     // 2. Fetch report and calendar to get society ID
        //     var report = await _reportRepo.GetByIdAsync(reportId);
        //     if (report != null)
        //     {
        //         var societyId = await _calendarRepo.GetSocietyIdByCalendarIdAsync(report.CalendarId);

        //         // 3. Trigger Committee Constitution (FR-AUD-5.0)
        //         await _committeeService.ConstituteCommitteeAsync(societyId, reportId);

        //         // 4. Trigger Audit Fee Task (FR-AUD-3.0)
        //         await _feeService.TriggerFeeTaskAsync(societyId, reportId);

        //         // 5. Send Notifications (FR-AUD-4.0)
        //         await _notificationService.SendCompletionIntimationsAsync(reportId, societyId);
        //     }
        // }
        // public async Task<PagedResult<AuditReport>> AuditReportSrAuditorView(long? reportId, string? Status, int pageNumber, int pageSize)
        // {
        //     var items = (await _repo.GetAuditReportSrAuditor(reportId, Status, pageNumber, pageSize))?.ToList() ?? new List<AuditReport>();

        //     var totalCount = items.Count;

        //     return new PagedResult<AuditReport>
        //     {
        //         Items = items,
        //         TotalCount = totalCount,
        //         PageNumber = pageNumber,
        //         PageSize = pageSize
        //     };
        // }
        // public async Task<PagedResult<AuditReport>> AuditReportAuditOfficerView(long? reportId, string? Status, int pageNumber, int pageSize)
        // {
        //     var items = (await _repo.GetReportAuditOfficer(reportId, Status, pageNumber, pageSize))?.ToList() ?? new List<AuditReport>();

        //     var totalCount = items.Count;

        //     return new PagedResult<AuditReport>
        //     {
        //         Items = items,
        //         TotalCount = totalCount,
        //         PageNumber = pageNumber,
        //         PageSize = pageSize
        //     };
        // }
        // public async Task<PagedResult<AuditReport>> AuditReportChiefAuditorView(long? reportId, string? Status, int pageNumber, int pageSize)
        // {
        //     var items = (await _repo.GetAuditReportChiefAuditor(reportId, Status, pageNumber, pageSize))?.ToList() ?? new List<AuditReport>();

        //     var totalCount = items.Count;

        //     return new PagedResult<AuditReport>
        //     {
        //         Items = items,
        //         TotalCount = totalCount,
        //         PageNumber = pageNumber,
        //         PageSize = pageSize
        //     };
        // }
    }
}

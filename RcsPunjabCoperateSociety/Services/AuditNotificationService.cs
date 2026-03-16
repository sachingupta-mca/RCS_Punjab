using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditNotificationService : IAuditNotificationService
    {
        private readonly IAuditReportRepository _reportRepo;
        private readonly ICommitteeRepository _societyRepo;

        public AuditNotificationService(IAuditReportRepository reportRepo, ICommitteeRepository societyRepo)
        {
            _reportRepo = reportRepo;
            _societyRepo = societyRepo;
        }

        // public async Task SendCompletionIntimationsAsync(long reportId, Guid societyId)
        // {
        //     var report = await _reportRepo.GetByIdAsync(reportId);
        //     var society = await _societyRepo.GetByIdAsync(societyId);

        //     if (report == null || society == null) return;

        //     // 1. Intimation to Concerned DR/AR (Always required)
        //     await SendEmailAsync("AR/DR", "Audit Report Completed", $"Audit for {societyId} is completed.");

        //     // 2. Apex/Special Institutions: Intimation to MD
        //     if (society.SocietyType?.ToUpper() == "APEX")
        //     {
        //         await SendEmailAsync("Society MD", "Audit Completion Notice", "Your society audit is completed. Please review paras.");
        //     }

        //     // 3. Special Report > 5 Lacs: Intimation to FCC office
        //     if (report.ReportType == "SPECIAL")
        //     {
        //         decimal totalAmount = report.Paras?.Sum(p => p.AmountInvolved ?? 0) ?? 0;
        //         if (totalAmount > 500000)
        //         {
        //             await SendEmailAsync("FCC Office", "Critical Audit Findings", $"Special report {reportId} has paras exceeding 5 Lacs.");
        //         }
        //     }
        // }

        // private Task SendEmailAsync(string recipient, string subject, string body)
        // {
        //     // Implementation for sending email/SMS would go here
        //     // Mocking for now as per system design
        //     Console.WriteLine($"[NOTIFICATION] To: {recipient}, Subject: {subject}");
        //     return Task.CompletedTask;
        // }
    }
}

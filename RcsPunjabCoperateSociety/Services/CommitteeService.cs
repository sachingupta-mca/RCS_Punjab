using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RcsPunjabCoperateSociety.Services
{
    public class CommitteeService : ICommitteeService
    {
        private readonly ICommitteeRepository _committeeRepo;
        private readonly IAuditReportRepository _reportRepo;

        public CommitteeService(ICommitteeRepository committeeRepo, IAuditReportRepository reportRepo)
        {
            _committeeRepo = committeeRepo;
            _reportRepo = reportRepo;
        }

        // public async Task ConstituteCommitteeAsync(Guid societyId, long reportId)
        // {
        //     var society = await _committeeRepo.GetByIdAsync(societyId);
        //     if (society == null) throw new Exception("Society not found");

        //     var committee = new Committee
        //     {
        //         SocietyId = societyId,
        //         Status = "ACTIVE",
        //         CreatedOn = DateTime.UtcNow
        //     };

        //     // Logic Tree for Committee Level
        //     if (society.SocietyType?.ToUpper() == "PRIMARY")
        //     {
        //         if (society.AnnualIncome < 1500000) // 15 Lacs
        //         {
        //             committee.CommitteeLevel = CommitteeLevels.ARLevel;
        //         }
        //         else
        //         {
        //             committee.CommitteeLevel = CommitteeLevels.DRLevel;
        //         }
        //     }
        //     else if (society.SocietyType?.ToUpper() == "CENTRAL")
        //     {
        //         committee.CommitteeLevel = CommitteeLevels.JRLevel;
        //     }
        //     else if (society.SocietyType?.ToUpper() == "APEX")
        //     {
        //         committee.CommitteeLevel = CommitteeLevels.ChiefLevel;
        //     }
        //     else
        //     {
        //         committee.CommitteeLevel = CommitteeLevels.ARLevel; // Fallback
        //     }

        //     // Mocking officer assignment for logic demonstration
        //     // In a real system, these would be looked up based on JurisdictionId and Level
        //     committee.ChairmanUserId = Guid.NewGuid(); 
        //     committee.ConvenorUserId = Guid.NewGuid();

        //     await _committeeRepo.SaveAsync(committee);

        //     // Fetch report to get paras
        //     var report = await _reportRepo.GetByIdAsync(reportId);
        //     if (report != null && report.Paras != null)
        //     {
        //         foreach (var para in report.Paras)
        //         {
        //             if (para.ParaStatus == AuditParaStatus.Active)
        //             {
        //                 // Logic to assign para to committee would go here
        //                 // For now, ensuring paras are in the right state
        //             }
        //         }
        //     }
        // }
    }
}

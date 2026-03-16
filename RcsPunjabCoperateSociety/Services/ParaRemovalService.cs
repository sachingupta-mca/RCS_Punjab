using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;
using System;
using System.Threading.Tasks;

namespace RcsPunjabCoperateSociety.Services
{
    public class ParaRemovalService : IParaRemovalService
    {
        private readonly IAuditReportRepository _repo;

        public ParaRemovalService(IAuditReportRepository repo)
        {
            _repo = repo;
        }

        // public async Task SubmitSocietyReplyAsync(SocietyParaReplyDto dto)
        // {
        //     var para = await _repo.GetParaByIdAsync(dto.ParaId);
        //     if (para == null) throw new Exception("Para not found");

        //     para.SocietyReplyText = dto.ReplyText;
        //     para.SocietyEvidencePath = dto.EvidencePath;
        //     para.ParaStatus = AuditParaStatus.ReplySubmitted;

        //     await _repo.UpdateParaAsync(para);
        // }

        // public async Task ConvenerReviewAsync(ConvenerParaReviewDto dto)
        // {
        //     var para = await _repo.GetParaByIdAsync(dto.ParaId);
        //     if (para == null) throw new Exception("Para not found");

        //     if (string.IsNullOrEmpty(dto.MeetingProceedingsPath))
        //         throw new Exception("Meeting Proceedings document is required for review.");

        //     para.MeetingProceedingsPath = dto.MeetingProceedingsPath;
            
        //     if (dto.Action == "FORWARD_FOR_APPROVAL")
        //     {
        //         para.ParaStatus = AuditParaStatus.PendingChairmanApproval;
        //     }
        //     else
        //     {
        //         para.ParaStatus = AuditParaStatus.Active; // Send back to society for more info
        //     }

        //     await _repo.UpdateParaAsync(para);
        // }

        // public async Task ChairmanDecisionAsync(ChairmanParaDecisionDto dto)
        // {
        //     var para = await _repo.GetParaByIdAsync(dto.ParaId);
        //     if (para == null) throw new Exception("Para not found");

        //     if (dto.Decision == "REMOVE")
        //     {
        //         para.ParaStatus = AuditParaStatus.ParaRemoved;
        //         para.RemovedByUserID = dto.ChairmanUserId;
        //         para.RemovedAt = DateTime.UtcNow;
        //     }
        //     else
        //     {
        //         para.ParaStatus = AuditParaStatus.Rejected;
        //     }

        //     await _repo.UpdateParaAsync(para);
        // }
    }
}

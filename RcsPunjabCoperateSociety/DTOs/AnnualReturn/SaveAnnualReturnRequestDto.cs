using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace RcsPunjabCoperateSociety.DTOs.AnnualReturn
{
    public class SaveAnnualReturnRequestDto
    {
        public Guid? AnnualReturnId { get; set; }

        public string ActionCode { get; set; } = "SAVE"; // SAVE | SUBMIT | Resubmit ...

        public Guid UserId { get; set; }

        // files
        public IFormFile? AnnualReturnPdf { get; set; }
        public IFormFile? AuditedStatementPdf { get; set; }
        public IFormFile? SurplusDisposalPdf { get; set; }
        public IFormFile? ListOfAmendmentsPdf { get; set; }
        public IFormFile? DeclarationMeetingAndConductOfElectionsPdf { get; set; }
        public IFormFile? MisappropriationOrEmbezzlementOfFundsPdf { get; set; }
        public IFormFile? AdmissionAndTerminationOfMembersPdf { get; set; }
        public IFormFile? OtherInformationPdf { get; set; }

        // amendment text
        public string FinancialYear { get; set; }
        public string MembersAdmitted { get; set; }
        public string MembersTerminated { get; set; }
        public DateTime DateOfAgm { get; set; }
        public string? Remarks { get; set; }
    }
}

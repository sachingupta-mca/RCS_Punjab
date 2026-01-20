using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Requests
{
    public class SaveDraftAmendmentRequestDto
    {
        public Guid? AmendmentId { get; set; }
        public Guid SocietyId { get; set; }

        public string ActionCode { get; set; } = "SAVE"; // SAVE | AMEND_SUBMIT | AMEND_RETURN ...

        public string? Remarks { get; set; }

        // files
        [Required]
        public IFormFile? ResolutionPdf { get; set; }
        [Required]
        public IFormFile? NoticePdf { get; set; }
        [Required]
        public IFormFile? AmendmentPdf { get; set; }
        [Required]
        public IFormFile? Rule10Certificate { get; set; }

        // amendment text
        public string ExistingClauseText { get; set; }
        public string ProposedClauseText { get; set; }
        public string JustificationText { get; set; }
        public DateTime GeneralMeetingDate { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Requests
{
    public class CreateOrUpdateDraftAmendmentRequestDto
    {
        public long? AmendmentId { get; set; }

        [Required]
        public long SocietyId { get; set; }

        [Required]
        public string ExistingClauseText { get; set; } = string.Empty;

        [Required]
        public string ProposedClauseText { get; set; } = string.Empty;

        [Required]
        public string JustificationText { get; set; } = string.Empty;

        [Required]
        public DateTime GeneralMeetingDate { get; set; }

        public bool IsModelByeLawAdoption { get; set; }
    }
}

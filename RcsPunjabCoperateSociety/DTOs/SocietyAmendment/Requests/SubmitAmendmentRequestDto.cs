using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Requests
{
    public class SubmitAmendmentRequestDto
    {
        [Required]
        public long AmendmentId { get; set; }
    }
}

namespace RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Responses
{
    public class SubmittedAmendmentListDto
    {
        public Guid AmendmentId { get; set; }
        public Guid SocietyId { get; set; }
        // public string AmendmentTitle { get; set; }
        public string Status { get; set; }
        public DateTime SubmittedAt { get; set; }
        public DateTime GeneralMeetingDate { get; set; }
    }
}

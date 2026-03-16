namespace RcsPunjabCoperateSociety.DTOs
{
    public class DisputeHearingDto
    {
        public Guid HearingId { get; set; }
        public Guid CaseId { get; set; }
        public DateTime HearingDate { get; set; }
        public TimeSpan? HearingTime { get; set; }
        public string Status { get; set; } = "";
        public bool PetitionerAttended { get; set; }
        public bool RespondentAttended { get; set; }
        public string? Proceedings { get; set; }
        public string? InternalNotes { get; set; }
        public DateTime? NextHearingDate { get; set; }
        public TimeSpan? NextHearingTime { get; set; }
        public bool IsFinalHearing { get; set; }
        public bool IsExParte { get; set; }
        public string? OrderText { get; set; }
        public string? OrderFilePath { get; set; }
        public Guid? ConductedBy { get; set; }
        public string? ConductedByName { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? UpdatedOn { get; set; }
    }
}

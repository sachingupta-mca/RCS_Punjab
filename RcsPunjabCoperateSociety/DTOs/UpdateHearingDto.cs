using System.Text.Json;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class UpdateHearingDto
    {
        public Guid HearingId { get; set; }
        public string? Proceedings { get; set; }
        public string? InternalNotes { get; set; }
        public bool PetitionerAttended { get; set; }
        public bool RespondentAttended { get; set; }
        public JsonDocument? PartiesAttended { get; set; }
        public DateTime? NextHearingDate { get; set; }
        public string? NextHearingTime { get; set; }
        public bool IsFinalHearing { get; set; }
        public bool IsExParte { get; set; }
        public string Status { get; set; } = "CONDUCTED";
    }
}

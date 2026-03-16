using System.Text.Json;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class CreateHearingDto
    {
        public Guid CaseId { get; set; }
        public DateTime HearingDate { get; set; }
        public string? HearingTime { get; set; }  // Changed to string to accept "HH:mm" or "HH:mm:ss" format
        public string? InternalNotes { get; set; }
        public Guid CreatedBy { get; set; }
    }
}

using System;

namespace RcsPunjabCoperateSociety.Models
{
    public class DisputeHearing
    {
        public Guid HearingId { get; set; }
        public Guid CaseId { get; set; }
        
        public DateTime HearingDate { get; set; }
        public TimeSpan? HearingTime { get; set; }
        
        public string? Proceedings { get; set; }
        public string? InternalNotes { get; set; }
        public DateTime? NextHearingDate { get; set; }
        
        public string? PartiesAttended { get; set; } // JSON or comma-separated list of attendees
        public bool IsFinalHearing { get; set; } = false;

        public string Status { get; set; } = "SCHEDULED"; // SCHEDULED, CONDUCTED, POSTPONED, CANCELLED
        public Guid? ConductedBy { get; set; }
        
        public DateTime CreatedOn { get; set; }
        public Guid CreatedBy { get; set; }
        public DateTime? UpdatedOn { get; set; }
        public Guid? UpdatedBy { get; set; }
    }
}

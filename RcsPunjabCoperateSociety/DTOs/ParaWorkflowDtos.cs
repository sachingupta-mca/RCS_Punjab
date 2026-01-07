using System;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class SocietyParaReplyDto
    {
        public long ParaId { get; set; }
        public string ReplyText { get; set; } = null!;
        public string? EvidencePath { get; set; }
    }

    public class ConvenerParaReviewDto
    {
        public long ParaId { get; set; }
        public string MeetingProceedingsPath { get; set; } = null!;
        public string Action { get; set; } = null!; // FORWARD_FOR_APPROVAL / REQUEST_MORE_INFO
    }

    public class ChairmanParaDecisionDto
    {
        public long ParaId { get; set; }
        public string Decision { get; set; } = null!; // REMOVE / REJECT
        public Guid ChairmanUserId { get; set; }
    }
}

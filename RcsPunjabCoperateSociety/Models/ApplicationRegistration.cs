using System;
using System.Collections.Generic;

namespace RcsPunjabCoperateSociety.Models;

public class ApplicationRegistration
{
    public Guid ApplicationId { get; set; }
    public Guid ApplicantUserId { get; set; }
    public int StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string? CurrentStatusCode { get; set; }
    public string? CurrentStatusName { get; set; }
    public DateTime CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? SubmittedOn { get; set; }
    public Guid? SubmittedBy { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public string? LatestReturnRemarks { get; set; }

    public SocietyContactDetails? SocietyContactDetails { get; set; }
    public IList<MemberDetail> Members { get; set; } = new List<MemberDetail>();
    public IList<DocumentUploadDetail> Documents { get; set; } = new List<DocumentUploadDetail>();
    public FeeDetail? FeeDetail { get; set; }

    public RcsPunjabCoperateSociety.Models.Society.SocietyMaster? SocietyDetails { get; set; }
}

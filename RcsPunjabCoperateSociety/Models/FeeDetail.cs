using System;

namespace RcsPunjabCoperateSociety.Models;

public class FeeDetail
{
    public Guid ApplicationId { get; set; }
    public int TotalMembers { get; set; }
    public decimal ShareCapital { get; set; }
    public decimal EstimatedRegistrationFee { get; set; }
    public decimal CalculatedRegistrationFee { get; set; }
    public DateTime CalculatedOn { get; set; }
    public Guid CalculatedBy { get; set; }
}

using System;

namespace RcsPunjabCoperateSociety.Models;

public class SocietyContactDetails
{
    public Guid ApplicationId { get; set; }
    public string ProposedSocietyName { get; set; } = string.Empty;
    public int TypeOfSocietyId { get; set; }
    public string TypeOfSocietyName { get; set; } = string.Empty;
    public int ApplicableActId { get; set; }
    public string ApplicableActName { get; set; } = string.Empty;
    public string AreaOfOperations { get; set; } = string.Empty;
    public int DistrictId { get; set; }
    public int BlockId { get; set; }
    public string DistrictName { get; set; } = string.Empty;
    public string PrimaryContactPersonName { get; set; } = string.Empty;
    public string ContactMobile { get; set; } = string.Empty;
    public string SocietyEmail { get; set; } = string.Empty;
    public string ProposedRegisteredAddress { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
}

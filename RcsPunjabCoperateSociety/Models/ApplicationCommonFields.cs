using System;

namespace RcsPunjabCoperateSociety.Models;

/// <summary>
/// Represents the exact 50 NCD common Details collected in Step 1.
/// </summary>
public class ApplicationCommonFields
{
    public Guid ApplicationId { get; set; }

    public string? CooperativeSocietyName { get; set; }
    public string? LocalLangaugeSocietyName { get; set; }
    public int? RegistrationAuthoritieId { get; set; }
    public int? ReferenceYear { get; set; }
    public DateTime? DateRegistration { get; set; }
    public string? RegistrationNumber { get; set; }
    public int? CooperativeSocietyTypeId { get; set; }
    public int? AreaOfOperationId { get; set; }
    public int? WaterBodyTypeId { get; set; }
    public int? SectorOfOperationType { get; set; }
    public int? SectorOfOperation { get; set; }
    public int? FunctionalStatus { get; set; }
    public int? LocationOfHeadQuarter { get; set; }
    public int? StateCode { get; set; }
    public int? DistrictCode { get; set; }
    public int? BlockCode { get; set; }
    public int? GramPanchayatCode { get; set; }
    public short? IsCoastal { get; set; }
    public int? VillageCode { get; set; }
    public int? UrbanLocalBodyTypeCode { get; set; }
    public int? UrbanLocalBodyCode { get; set; }
    public int? LocalityWardCode { get; set; }
    public int? Pincode { get; set; }
    public string? FullAddress { get; set; }
    public string? ContactPerson { get; set; }
    public int? Designation { get; set; }
    public string? Mobile { get; set; } // string maps better to avoid overflow
    public string? Landline { get; set; }
    public string? Email { get; set; }
    public int? MembersOfSociety { get; set; }
    public short? FinancialAudit { get; set; }
    public int? AuditCompleteYear { get; set; }
    public int? CategoryAudit { get; set; }
    public short? IsProfitMaking { get; set; }
    public decimal? AnnualTurnover { get; set; }
    public decimal? AnnualLoss { get; set; }
    public short? IsDividendPaid { get; set; }
    public decimal? DividendRate { get; set; }
    public int? OperationAreaLocation { get; set; }
    public string? BankType { get; set; }
    public string? CooperativeSocietyBankId { get; set; }
    public string? OtherBank { get; set; }
    public string? CooperativeId { get; set; }
    public string? PacsId { get; set; }
    public string? PanNo { get; set; }
    public string? GstNo { get; set; }
    public int? HowManyBranches { get; set; }
    public string? FullTimeSecretary { get; set; }
    public string? MobileNumberOfSecretary { get; set; } 
    public string? AlternateContactNoForPacs { get; set; }

    public short? IsAffiliatedUnion { get; set; }
    public string? AffiliatedUnionLevel { get; set; }
    public string? AffiliatedUnionName { get; set; }

    public int? MemberMaleGeneral { get; set; }
    public int? MemberMaleSc { get; set; }
    public int? MemberMaleSt { get; set; }
    public int? MemberMaleObc { get; set; }

    public int? MemberFemaleGeneral { get; set; }
    public int? MemberFemaleSc { get; set; }
    public int? MemberFemaleSt { get; set; }
    public int? MemberFemaleObc { get; set; }

    public int? MemberTransGeneral { get; set; }
    public int? MemberTransSc { get; set; }
    public int? MemberTransSt { get; set; }
    public int? MemberTransObc { get; set; }

    // Audit
    public DateTime? UpdatedOn { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime? CreatedOn { get; set; }
    public Guid? CreatedBy { get; set; }
}

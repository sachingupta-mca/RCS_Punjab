using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RcsPunjabCoperateSociety.Models.Society;

[Table("society_master")]
public class SocietyMaster
{
    [Key]
    [Column("society_id")]
    public Guid SocietyId { get; set; }

    [Column("application_id")]
    public Guid ApplicationId { get; set; }

    [Column("society_name")]
    public string SocietyName { get; set; } = string.Empty;

    [Column("registration_number")]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Column("registration_date")]
    public DateTime RegistrationDate { get; set; }

    [Column("status")]
    public string Status { get; set; } = string.Empty;

    [Column("registered_address")]
    public string RegisteredAddress { get; set; } = string.Empty;

    [Column("area_of_operations")]
    public string AreaOfOperations { get; set; } = string.Empty;

    [Column("type_of_society_id")]
    public int TypeOfSocietyId { get; set; }

    [Column("applicable_act_id")]
    public int ApplicableActId { get; set; }

    [Column("district_id")]
    public int DistrictId { get; set; }

    [Column("block_id")]
    public int BlockId { get; set; }

    [Column("certificate_number")]
    public string? CertificateNumber { get; set; }

    [Column("certificate_path")]
    public string? CertificatePath { get; set; }

    [Column("certificate_issued_on")]
    public DateTime? CertificateIssuedOn { get; set; }

    [Column("certificate_issued_by")]
    public Guid? CertificateIssuedBy { get; set; }

    [Column("created_on")]
    public DateTime CreatedOn { get; set; }

    [Column("created_by")]
    public Guid? CreatedBy { get; set; }
}

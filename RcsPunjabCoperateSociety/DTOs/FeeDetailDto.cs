using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class FeeDetailDto
{
    [Range(1, int.MaxValue)]
    public int TotalMembers { get; set; }

    [Range(0, double.MaxValue)]
    public decimal ShareCapital { get; set; }

    [Range(0, double.MaxValue)]
    public decimal EstimatedRegistrationFee { get; set; }

    [Range(0, double.MaxValue)]
    public decimal CalculatedRegistrationFee { get; set; }
}

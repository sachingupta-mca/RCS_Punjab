using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace RcsPunjabCoperateSociety.DTOs;

/// <summary>
/// Request DTO for saving Step 2 society-specific form data.
/// FormData is a flexible JSON object holding all fields for the selected society type.
/// </summary>
public class ApplicationSocietyFormDataRequestDto
{
    [Required]
    public Guid ApplicationId { get; set; }

    [Required]
    public int SocietyTypeId { get; set; }

    /// <summary>e.g. 'DAIRY', 'HOUSING', 'CREDIT'</summary>
    [Required, MaxLength(50)]
    public string SocietyTypeCode { get; set; } = string.Empty;

    /// <summary>
    /// JSON object containing society-type-specific field values.
    /// The Angular form serializes the dynamic form group into this JSON.
    /// </summary>
    [Required]
    public JsonElement FormData { get; set; }

    [Required]
    public Guid UpdatedByUserId { get; set; }
}

/// <summary>
/// Response DTO for society form data.
/// </summary>
public class ApplicationSocietyFormDataDto
{
    public Guid ApplicationId { get; set; }
    public int SocietyTypeId { get; set; }
    public string SocietyTypeCode { get; set; } = string.Empty;

    /// <summary>Raw JSON string of society-specific form fields.</summary>
    public string FormData { get; set; } = "{}";

    public DateTime? UpdatedOn { get; set; }
}

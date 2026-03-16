using System;
using System.Text.Json;

namespace RcsPunjabCoperateSociety.Models;

/// <summary>
/// Stores society-type-specific form data as JSON (Step 2).
/// All 30 society types share this table; FormData holds the key-value JSON.
/// </summary>
public class ApplicationSocietyFormData
{
    public Guid ApplicationId { get; set; }
    public int SocietyTypeId { get; set; }
    public string SocietyTypeCode { get; set; } = string.Empty;

    /// <summary>
    /// JSONB column: holds all society-specific field values for the selected society type.
    /// </summary>
    public string FormData { get; set; } = "{}";

    public DateTime? UpdatedOn { get; set; }
    public Guid? UpdatedBy { get; set; }
}

namespace RcsPunjabCoperateSociety.DTOs;

public class UrbanLocalBodyDto
{
    public int LocalbodyCode { get; set; }
    public string LocalBodyName { get; set; } = null!;
    public string? LocalBodyNameHindi { get; set; }
    public string? LocalBodyNameLocalLang { get; set; }
    public int LocalbodyTypeCode { get; set; }
}

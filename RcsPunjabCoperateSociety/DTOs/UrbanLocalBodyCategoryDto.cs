namespace RcsPunjabCoperateSociety.DTOs;

public class UrbanLocalBodyCategoryDto
{
    public int LocalbodyTypeCode { get; set; }
    public string LocalbodyTypeName { get; set; } = null!;
    public string? LocalbodyTypeNameHindi { get; set; }
    public string? LocalbodyTypeNameLocalLang { get; set; }
}

namespace RcsPunjabCoperateSociety.DTOs;

public class UlbWardDto
{
    public int WardCode { get; set; }
    public string WardName { get; set; } = null!;
    public string? WardNameHindi { get; set; }
    public string? WardNameLocal { get; set; }
    public int LocalBodyCode { get; set; }
}

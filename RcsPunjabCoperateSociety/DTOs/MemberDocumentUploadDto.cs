using Microsoft.AspNetCore.Http;

namespace RcsPunjabCoperateSociety.DTOs;

public class MemberDocumentUploadDto
{
    public IFormFile File { get; set; } = null!;
}

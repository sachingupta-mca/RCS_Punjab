using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace RcsPunjabCoperateSociety.DTOs;

public class DocumentUploadFormRequestDto
{
    public Guid? DocumentId { get; set; }

    [Required]
    public int DocumentTypeId { get; set; }

    [Required]
    public Guid UploadedByUserId { get; set; }

    [Required]
    public IFormFile File { get; set; } = default!;
}

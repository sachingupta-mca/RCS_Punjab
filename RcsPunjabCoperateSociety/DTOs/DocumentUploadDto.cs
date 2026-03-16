using System;
using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class DocumentUploadDto
{
    public Guid? DocumentId { get; set; }

    [Required]
    public int DocumentTypeId { get; set; }

    [Required]
    [MaxLength(256)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(512)]
    public string StoragePath { get; set; } = string.Empty;

    [Range(0, long.MaxValue)]
    public long FileSizeBytes { get; set; }
}

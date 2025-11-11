using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class DocumentsAndFeeRequestDto
{
    [Required]
    public Guid ApplicationId { get; set; }

    [Required]
    public Guid UpdatedByUserId { get; set; }

    [MinLength(1, ErrorMessage = "At least one document must be uploaded.")]
    public IList<DocumentUploadDto> Documents { get; set; } = new List<DocumentUploadDto>();

    [Required]
    public FeeDetailDto FeeDetail { get; set; } = new();
}

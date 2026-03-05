using System;
using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class ApplicationSubmissionRequestDto
{
    [Required]
    public Guid ApplicationId { get; set; }

    [Required]
    public Guid SubmittedByUserId { get; set; }

    [MaxLength(1024)]
    public string? Remarks { get; set; }
}

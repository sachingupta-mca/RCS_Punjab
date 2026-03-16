using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class MembersUpsertRequestDto
{
    [Required]
    public Guid ApplicationId { get; set; }

    [Required]
    public Guid UpdatedByUserId { get; set; }

    [MinLength(1, ErrorMessage = "At least one member is required.")]
    public IList<MemberDetailDto> Members { get; set; } = new List<MemberDetailDto>();

    public string? MemberCsvFileUrl { get; set; }
}

using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;

namespace DTOs.Amendments
{
    public class CreateModelAmendmentRequestDto
    {
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public IFormFile PdfFile { get; set; } = null!;
        public List<Guid> TargetSocietyIds { get; set; } = new();
    }
}

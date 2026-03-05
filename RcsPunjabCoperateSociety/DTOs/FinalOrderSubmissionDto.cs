using Microsoft.AspNetCore.Http;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class FinalOrderSubmissionDto
    {
        public string OrderText { get; set; } = "";
        public IFormFile? OrderPdfFile { get; set; }
    }
}

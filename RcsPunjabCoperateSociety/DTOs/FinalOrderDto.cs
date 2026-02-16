using Microsoft.AspNetCore.Http;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class FinalOrderDto
    {
        public Guid CaseId { get; set; }
        public string OrderText { get; set; } = "";
        public IFormFile? OrderFile { get; set; }
    }
}

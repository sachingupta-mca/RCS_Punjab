using Authorization.Common.Authorization;
using DTOs.Amendments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RcsPunjabCoperateSociety.Services.ModelAmendment;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Controllers.Amendments
{
    [ApiController]
    [Route("api/model-amendments")]
    public class ModelAmendmentController : ControllerBase
    {
        private readonly IModelAmendmentService _service;
        private readonly IWebHostEnvironment _env;

        public ModelAmendmentController(
            IModelAmendmentService service,
            IWebHostEnvironment env)
        {
            _service = service;
            _env = env;
        }

        // [Authorize(Policy = AppPermissions.ModelAmendmentCreate)]
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromForm] CreateModelAmendmentRequestDto request)
        {
            if (request.PdfFile == null || request.PdfFile.Length == 0)
                return BadRequest("PDF file is required.");

            if (!request.PdfFile.ContentType.Equals("application/pdf",
                StringComparison.OrdinalIgnoreCase))
                return BadRequest("Only PDF files are allowed.");

            // if (!request.TargetSocietyIds.Any())
            //    return BadRequest("At least one target society is required.");

            // var userId = Guid.Parse(
            //     User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var userId = Guid.Empty; // Placeholder for testing without auth

            var uploadRoot = Path.Combine(
                _env.ContentRootPath, "uploads", "model-amendments");

            Directory.CreateDirectory(uploadRoot);

            var fileName = $"{Guid.NewGuid()}.pdf";
            var filePath = Path.Combine(uploadRoot, fileName);

            await using var fs = new FileStream(filePath, FileMode.Create);
            await request.PdfFile.CopyToAsync(fs);

            var id = await _service.CreateAndPushAsync(
                request.Title,
                request.Description,
                filePath,
                userId,
                request.TargetSocietyIds);

            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        // [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var amendments = await _service.GetAllAsync();
            var dtos = amendments.Select(a => new ModelAmendmentResponseDto
            {
                ModelAmendmentId = a.model_amendment_id,
                Title = a.title,
                Description = a.description,
                PdfPath = a.pdf_path,
                CreatedAt = a.created_at
            });

            return Ok(dtos);
        }

        // [Authorize(Policy = AppPermissions.ModelAmendmentView)]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var amendment = await _service.GetByIdAsync(id);
            if (amendment == null)
                return NotFound();

            return Ok(new ModelAmendmentResponseDto
            {
                ModelAmendmentId = amendment.model_amendment_id,
                Title = amendment.title,
                Description = amendment.description,
                PdfPath = amendment.pdf_path,
                CreatedAt = amendment.created_at
            });
        }
    }
}

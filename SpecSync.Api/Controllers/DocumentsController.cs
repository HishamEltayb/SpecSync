using Microsoft.AspNetCore.Mvc;
using SpecSync.Domain.Interfaces;

namespace SpecSync.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _documentService;

    public DocumentsController(IDocumentService documentService)
    {
        _documentService = documentService;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadDocument(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded");
        }

        if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Only PDF files are supported");
        }

        using var stream = file.OpenReadStream();
        var documentId = await _documentService.UploadDocumentAsync(stream, file.FileName);

        return Ok(new { DocumentId = documentId, Message = "Document uploaded successfully" });
    }
}

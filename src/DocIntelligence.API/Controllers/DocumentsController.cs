using DocIntelligence.Application.Commands;
using DocIntelligence.Application.Queries;
using DocIntelligence.Application.DTOs;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DocIntelligence.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class DocumentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private static readonly string[] AllowedContentTypes =
    [
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "text/plain"
    ];

    public DocumentsController(IMediator mediator) => _mediator = mediator;

    /// <summary>Upload and index a document (PDF, DOCX, or TXT)</summary>
    [HttpPost("upload")]
    [RequestSizeLimit(20 * 1024 * 1024)] // 20 MB limit
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file provided." });

        if (!AllowedContentTypes.Contains(file.ContentType))
            return BadRequest(new { error = $"Unsupported file type. Allowed: PDF, DOCX, TXT." });

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);

        var command = new UploadDocumentCommand(file.FileName, file.ContentType, ms.ToArray());
        var result = await _mediator.Send(command, ct);

        return Accepted(new { documentId = result.Id, status = result.Status.ToString() });
    }

    /// <summary>List all documents with pagination</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _mediator.Send(new GetDocumentsQuery(page, pageSize), ct);
        return Ok(result);
    }

    /// <summary>Delete a document and all its chunks from SQL and Qdrant.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteDocumentCommand(id), ct);
        return NoContent();
    }

    /// <summary>Semantic search across all indexed documents (or scoped to one)</summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string q,
        [FromQuery] Guid? documentId = null,
        [FromQuery] int topK = 5,
        [FromQuery] float minScore = 0.70f,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest(new { error = "Query parameter 'q' is required." });

        var query = new SearchDocumentQuery(q, documentId, topK, minScore);
        var results = await _mediator.Send(query, ct);
        return Ok(results);
    }
}

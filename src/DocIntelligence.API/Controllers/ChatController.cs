using DocIntelligence.Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DocIntelligence.API.Controllers;

/// <summary>
/// Convenience controller for single-document chat via the document-scoped URL.
/// For multi-document sessions use POST /api/chats instead.
/// </summary>
[ApiController]
[Route("api/documents/{documentId}/chat")]
[Produces("application/json")]
public class ChatController : ControllerBase
{
    private readonly IMediator _mediator;
    public ChatController(IMediator mediator) => _mediator = mediator;

    public record ChatRequest(string Question, Guid? SessionId = null);

    /// <summary>
    /// Ask a question about a single document.
    /// Pass SessionId to continue an existing conversation; omit to start a new one.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Chat(
        Guid documentId,
        [FromBody] ChatRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest(new { error = "Question cannot be empty." });

        // Wrap the single ID in a list — the command now works with multiple documents
        var command = new ChatWithDocumentCommand([documentId], request.SessionId, request.Question);
        var result = await _mediator.Send(command, ct);
        return Ok(result);
    }
}

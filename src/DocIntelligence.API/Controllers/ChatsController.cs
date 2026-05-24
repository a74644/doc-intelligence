using DocIntelligence.Application.Commands;
using DocIntelligence.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DocIntelligence.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ChatsController : ControllerBase
{
    private readonly IMediator _mediator;
    public ChatsController(IMediator mediator) => _mediator = mediator;

    // ── POST /api/chats ───────────────────────────────────────────────────────

    /// <summary>
    /// Ask a question across one or more indexed documents.
    /// Omit <c>sessionId</c> to start a new conversation; supply it to continue an existing one.
    /// </summary>
    /// <remarks>
    /// Example — new multi-document session:
    /// <code>
    /// POST /api/chats
    /// {
    ///   "documentIds": ["&lt;docId1&gt;", "&lt;docId2&gt;"],
    ///   "question": "Compare the revenue figures in both reports."
    /// }
    /// </code>
    /// Example — continue existing session:
    /// <code>
    /// POST /api/chats
    /// {
    ///   "sessionId": "&lt;existingSessionId&gt;",
    ///   "question": "Which document had the higher margin?"
    /// }
    /// </code>
    /// </remarks>
    [HttpPost]
    public async Task<IActionResult> Chat(
        [FromBody] ChatRequest body,
        CancellationToken ct)
    {
        // Continuing an existing session — documentIds come from the session itself
        if (body.SessionId.HasValue)
        {
            if (string.IsNullOrWhiteSpace(body.Question))
                return BadRequest(new { error = "Question is required." });

            var result = await _mediator.Send(
                new ChatWithDocumentCommand([], body.SessionId, body.Question), ct);
            return Ok(result);
        }

        // New session — documentIds are required
        if (body.DocumentIds is not { Count: > 0 })
            return BadRequest(new { error = "At least one documentId is required to start a new session." });

        if (string.IsNullOrWhiteSpace(body.Question))
            return BadRequest(new { error = "Question is required." });

        var newResult = await _mediator.Send(
            new ChatWithDocumentCommand(body.DocumentIds, null, body.Question), ct);
        return Ok(newResult);
    }

    // ── GET /api/chats ────────────────────────────────────────────────────────

    /// <summary>List all chat sessions, optionally filtered to those that include a document.</summary>
    [HttpGet]
    public async Task<IActionResult> GetHistory(
        [FromQuery] Guid? documentId = null,
        CancellationToken ct = default)
    {
        var result = await _mediator.Send(new GetChatHistoryQuery(documentId), ct);
        return Ok(result);
    }

    // ── GET /api/chats/{sessionId} ────────────────────────────────────────────

    /// <summary>Load a single chat session with all its messages.</summary>
    [HttpGet("{sessionId:guid}")]
    public async Task<IActionResult> GetSession(Guid sessionId, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetChatSessionQuery(sessionId), ct);
        return Ok(result);
    }

    // ── DELETE /api/chats/{sessionId} ────────────────────────────────────────

    /// <summary>Permanently delete a chat session and all its messages.</summary>
    [HttpDelete("{sessionId:guid}")]
    public async Task<IActionResult> Delete(Guid sessionId, CancellationToken ct)
    {
        await _mediator.Send(new DeleteChatSessionCommand(sessionId), ct);
        return NoContent();
    }

    // ── PATCH /api/chats/{sessionId} ──────────────────────────────────────────

    /// <summary>Rename a chat session.</summary>
    [HttpPatch("{sessionId:guid}")]
    public async Task<IActionResult> Rename(
        Guid sessionId,
        [FromBody] RenameRequest body,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body?.Title))
            return BadRequest(new { error = "Title is required." });

        await _mediator.Send(new RenameChatSessionCommand(sessionId, body.Title), ct);
        return NoContent();
    }
}

// ── Request models ────────────────────────────────────────────────────────────

/// <summary>
/// Body for POST /api/chats.
/// Either supply <see cref="DocumentIds"/> (new session) or <see cref="SessionId"/> (continue).
/// </summary>
public record ChatRequest(
    List<Guid>?  DocumentIds,   // required for new sessions
    Guid?        SessionId,     // required to continue an existing session
    string       Question);

public record RenameRequest(string Title);

# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Build
dotnet build DocIntelligence.sln

# Run all tests
dotnet test

# Run a single test class
dotnet test --filter "FullyQualifiedName~ChunkingServiceTests"

# Run a single test method
dotnet test --filter "FullyQualifiedName~UploadDocumentCommandTests.Handle_ValidDocument_ReturnsIndexedStatus"

# Run the API (local, requires Docker infra running)
cd src/DocIntelligence.API && dotnet run

# Start infrastructure only (SQL Server + Qdrant)
docker compose up -d sqlserver qdrant

# Start full stack
docker compose up -d

# EF Core migrations
dotnet ef migrations add <MigrationName> --project src/DocIntelligence.Infrastructure --startup-project src/DocIntelligence.API
dotnet ef database update --project src/DocIntelligence.Infrastructure --startup-project src/DocIntelligence.API
```

**API runs at:** `http://localhost:5175` (local) or `http://localhost:5000` (Docker)  
**Swagger UI:** `/swagger`

## Configuration

API keys are loaded from `appsettings.Development.json` (gitignored — create locally from the template in `appsettings.json`) or from `.env` for Docker Compose. The `docker-compose.yml` reads `${OPENROUTER_API_KEY}` and `${HUGGINGFACE_API_KEY}` from `.env`.

Critical config values in `appsettings.json`:
- `Qdrant:VectorSize` must match the embedding model's output dimension. `all-MiniLM-L6-v2` → **384**. Changing models requires recreating the Qdrant collection and re-indexing all documents.
- `Qdrant:MinScore` is set to `0.30` (not the usual `0.70`) because `all-MiniLM-L6-v2` produces cosine similarity scores in the `0.0–0.5` range, much lower than OpenAI embeddings.

## Architecture

**4-layer Clean Architecture** with strict dependency flow: `API → Application → Domain ← Infrastructure`

```
DocIntelligence.Domain       — Entities (Document, DocumentChunk, ChatSession, ChatMessage)
                               Enums (DocumentStatus: Pending → Processing → Indexed | Failed)
                               No external dependencies. Entities use static factory methods + private setters.

DocIntelligence.Application  — CQRS handlers via MediatR. All external service contracts live here as interfaces.
                               Commands: UploadDocumentCommand, ChatWithDocumentCommand
                               Queries:  SearchDocumentQuery
                               DTOs:     DocumentDto, SearchResultDto, ChatSessionDto, etc.

DocIntelligence.Infrastructure — Implementations of Application interfaces. Registered in DependencyInjection.cs.
                                  AI/     — EmbeddingService (wraps SK), RagService, HuggingFaceEmbeddingGenerationService
                                  Parsing/ — DocumentParserService (PDF via PdfPig, DOCX via OpenXml, TXT)
                                             ChunkingService (whitespace tokenization, 500 tokens, 50 overlap)
                                  Persistence/ — EF Core AppDbContext, repositories, UnitOfWork, Migrations/
                                  VectorStore/ — QdrantVectorStoreService (gRPC port 6334)

DocIntelligence.API          — ASP.NET Core 8 controllers, GlobalExceptionMiddleware, Program.cs
                               Startup: runs MigrateAsync() + EnsureCollectionExistsAsync() before serving requests.
```

**Dual storage pattern:** Every indexed document is stored in two places simultaneously:
- **SQL Server** (`DocumentChunks` table): chunk text + metadata, queryable by EF Core
- **Qdrant** (collection `doc_chunks`): embedding vectors with `document_id` and `content` as payload

The `DocumentChunk.Id` (GUID) is the shared key — it's the `PointId.Uuid` in Qdrant and the PK in SQL Server.

## Key Data Flows

**Upload pipeline** (`UploadDocumentCommand`):
1. `DocumentParserService.ExtractTextAsync` → raw text
2. `ChunkingService.Chunk` → `TextChunk[]` (500-word windows, 50-word overlap)
3. `EmbeddingService.GenerateEmbeddingsBatchAsync` → single HuggingFace API call for all chunks
4. `IDocumentRepository.AddChunksAsync` → SQL Server
5. `IVectorStoreService.UpsertVectorsAsync` → Qdrant
6. `Document.MarkIndexed()` → status → SQL Server

**Chat pipeline** (`ChatWithDocumentCommand` → `RagService.AskAsync`):
1. Embed the question (HuggingFace)
2. Search Qdrant for top-5 similar chunks filtered by `document_id`
3. Build a grounded prompt with retrieved context (last 6 chat turns for multi-turn support)
4. `IChatCompletionService.GetChatMessageContentAsync` (Semantic Kernel → OpenRouter)
5. Persist user + assistant messages to `ChatSession`

**Search pipeline** (`SearchDocumentQuery`):
1. Embed the query string
2. Search Qdrant (optional `documentId` filter)
3. Batch-fetch document names from SQL Server to avoid N+1

## Semantic Kernel Integration

`DependencyInjection.cs` wires SK as a singleton. The SK `Kernel` is registered directly; `IChatCompletionService` is extracted from it and also registered — both are available for injection.

- **Chat**: `AddOpenAIChatCompletion` pointed at `https://openrouter.ai/api/v1` (OpenAI-compatible)
- **Embeddings**: `HuggingFaceEmbeddingGenerationService` is a hand-rolled `ITextEmbeddingGenerationService` that calls `router.huggingface.co` directly (the SK HuggingFace preview connector version doesn't align with SK 1.30 stable)

To swap the LLM provider, replace `AddOpenAIChatCompletion` with `AddAzureOpenAIChatCompletion` in `DependencyInjection.cs` — no other code changes required.

## Testing

Tests use xUnit + Moq + FluentAssertions. All external dependencies are mocked via interfaces.

Unit tests live in `tests/DocIntelligence.Tests/Unit/`. No integration tests yet — `UploadDocumentCommandTests` mocks all five infrastructure interfaces to test handler logic in isolation.

When adding a new `IRequest` handler, mock all injected interfaces and use `NullLogger<T>.Instance` for the logger.

## Known Gaps (from README roadmap)

- `GET /api/documents` returns a placeholder — `GetDocumentsQuery` handler not yet implemented
- Chunker uses whitespace tokenization (1 word ≈ 1 token) — not exact; upgrade path is `Microsoft.ML.Tokenizers.TiktokenTokenizer`
- Upload pipeline is synchronous — large documents will block the request thread
- No auth, no rate limiting
- `DeleteByDocumentIdAsync` exists on `IVectorStoreService` but no API endpoint or command exposes it

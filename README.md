# DocIntelligence

A full-stack **RAG (Retrieval-Augmented Generation)** document intelligence platform — upload PDFs, DOCX, or TXT files, then chat with them using natural language. Supports multi-document sessions where questions are answered by searching across all selected documents simultaneously.

> **Stack:** ASP.NET Core 8 · Semantic Kernel · Qdrant · EF Core · React 18 · TypeScript · Docker

---

## Demo

| Upload & Index | Multi-Document Chat | Chat History |
|:-:|:-:|:-:|
| Drag-and-drop PDF/DOCX/TXT | Select multiple docs, ask cross-document questions | Persistent sessions with rename & delete |

**Live flow:**
1. Upload one or more documents → they are parsed, chunked, embedded, and indexed into Qdrant
2. Open the Chat tab → select any combination of indexed documents
3. Ask a question → the RAG pipeline retrieves the top-5 most relevant chunks across all selected documents and grounds the LLM's answer in them
4. Continue the conversation — full multi-turn memory with up to 6 prior turns in context

---

## Architecture

Clean Architecture with strict one-way dependency flow:

```
┌─────────────────────────────────────────────────┐
│          React 18 + TypeScript (SPA)            │
│         served from ASP.NET Core wwwroot        │
└────────────────────┬────────────────────────────┘
                     │ HTTP / REST
┌────────────────────▼────────────────────────────┐
│              ASP.NET Core 8 Web API             │
│   DocumentsController  ChatsController          │
│        GlobalExceptionMiddleware                │
└──────────────┬──────────────┬───────────────────┘
               │  MediatR     │ CQRS
    ┌──────────▼──────────────▼──────────┐
    │         Application Layer          │
    │  Commands          Queries         │
    │  UploadDocument    GetDocuments    │
    │  ChatWithDocument  SearchDocument  │
    │  DeleteDocument    GetChatHistory  │
    │  DeleteChatSession GetChatSession  │
    └──────────┬──────────────┬──────────┘
               │              │  (interfaces only — DIP)
    ┌──────────▼──────────────▼──────────────────────────┐
    │                Infrastructure Layer                  │
    │                                                      │
    │  ┌─────────────┐  ┌──────────────┐  ┌───────────┐  │
    │  │ Document    │  │ Embedding    │  │ RAG       │  │
    │  │ Parser      │  │ Service      │  │ Service   │  │
    │  │ (PdfPig,    │  │ (HuggingFace │  │ (Semantic │  │
    │  │  OpenXml)   │  │  Inference)  │  │  Kernel)  │  │
    │  └──────┬──────┘  └──────┬───────┘  └─────┬─────┘  │
    │         │                │                 │         │
    │  ┌──────▼──────┐  ┌──────▼───────┐  ┌─────▼─────┐  │
    │  │  Chunking   │  │    Qdrant    │  │ EF Core + │  │
    │  │  Service    │  │  Vector Store│  │SQL Server │  │
    │  └─────────────┘  └──────────────┘  └───────────┘  │
    └─────────────────────────────────────────────────────┘
```

### Dual storage pattern

Every indexed document lives in two stores simultaneously:

| Store | What | Why |
|---|---|---|
| **SQL Server** | Document metadata, raw chunk text, chat sessions | Relational queries, audit trail, EF migrations |
| **Qdrant** | 384-dim embedding vectors with `document_id` payload | Sub-millisecond ANN search, filterable by document |

`DocumentChunk.Id` (GUID) is the shared key — it's the EF primary key *and* the Qdrant `PointId.Uuid`.

---

## Tech Stack

| Concern | Choice | Rationale |
|---|---|---|
| API | ASP.NET Core 8 | Production-grade; Controllers for full Swagger support |
| CQRS | MediatR 12 | Clean separation of commands/queries without ceremony |
| AI orchestration | Semantic Kernel 1.30 | Provider-agnostic; swap LLMs via config, not code |
| LLM | OpenRouter (`nvidia/nemotron-super-49b:free`) | OpenAI-compatible; free-tier models for dev/demo |
| Embeddings | HuggingFace Inference API — `all-MiniLM-L6-v2` (384d) | Free cloud inference, no GPU required |
| Vector DB | Qdrant (gRPC, self-hosted) | Purpose-built HNSW indexing; filterable payload |
| ORM | EF Core 8 + SQL Server 2022 | Code-first migrations, change tracking, Unit of Work |
| PDF | PdfPig | Pure .NET — zero native dependencies |
| DOCX | DocumentFormat.OpenXml | Official Microsoft library |
| Frontend | React 18 + TypeScript + Vite | Fast HMR, strict typing, built to `wwwroot` |
| Styling | Tailwind CSS | Utility-first; zero runtime overhead |
| Testing | xUnit + Moq + FluentAssertions | Industry-standard .NET test stack |
| Containers | Docker Compose | One-command dev environment |

---

## Key Design Decisions

**Clean Architecture over feature folders**  
Domain and Application layers have zero infrastructure dependencies. Swapping SQL Server for PostgreSQL or Qdrant for pgvector requires changes only in the Infrastructure project.

**CQRS with MediatR**  
Every use case is a self-contained command or query handler. Controllers are thin — they translate HTTP to a MediatR request and return the result. No business logic leaks into controllers.

**Semantic Kernel as the AI abstraction**  
`IChatCompletionService` is registered from the SK kernel, meaning the rest of the codebase never imports an OpenAI or Azure SDK directly. Switching from OpenRouter to Azure OpenAI is a one-line change in `DependencyInjection.cs`.

**Custom HuggingFace embedding connector**  
SK's official HuggingFace preview connector version doesn't align with SK 1.30 stable. A hand-rolled `ITextEmbeddingGenerationService` (~50 lines) calls `router.huggingface.co` directly and stays in sync with the stable SK release.

**Multi-document RAG via Qdrant's `Should` (OR) filter**  
When a chat session spans multiple documents, a single Qdrant search is issued with a `Should` filter across all document IDs. Chunks from every selected document compete in the same ANN search pool — the best-scoring chunks win regardless of which document they came from.

**Many-to-many `ChatSession ↔ Document`**  
`ChatSessionDocument` join entity with a composite PK `(ChatSessionId, DocumentId)`. The session is immutably bound to its documents at creation time; adding documents to an existing session requires starting a new session.

**Qdrant-first delete**  
`DeleteDocumentCommand` removes vectors from Qdrant before touching SQL. Qdrant's delete is idempotent — if it fails, the SQL row is still intact and the operation can be safely retried.

---

## Getting Started

**Prerequisites:** [Docker Desktop](https://www.docker.com/products/docker-desktop/) only — no .NET SDK or Node needed on the host.

You need two free API keys:

| Variable | Service | Purpose | Get it |
|---|---|---|---|
| `OPENROUTER_API_KEY` | [OpenRouter](https://openrouter.ai) | LLM chat completions | Free — no credit card · **Keys → Create Key** |
| `HUGGINGFACE_API_KEY` | [HuggingFace](https://huggingface.co) | Text embeddings | Free — **Settings → Access Tokens → New token (read)** |

### Setup

**1. Create a `.env` file** in the project root:

```env
# Required — API keys
OPENROUTER_API_KEY=sk-or-v1-xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx
HUGGINGFACE_API_KEY=hf_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx

# Optional — override the default models
OPENROUTER_CHAT_MODEL=nvidia/nemotron-3-super-120b-a12b:free
HUGGINGFACE_EMBEDDING_MODEL=sentence-transformers/all-MiniLM-L6-v2
```

The two model variables are optional — if omitted, Docker uses the defaults shown above. Change them only if you want to swap models (note: changing the embedding model requires recreating the Qdrant collection and re-indexing all documents).

**2. Start everything:**

```bash
docker compose up -d --build
```

On first start, the API waits for SQL Server to be healthy, runs EF Core migrations, and creates the Qdrant collection — all automatically (~15 s).

| Service | URL |
|---|---|
| App (React UI) | `http://localhost:5001` |
| Swagger UI | `http://localhost:5001/swagger` |
| Qdrant Dashboard | `http://localhost:6333/dashboard` |

---

## API Reference

### Documents

```
POST   /api/documents/upload          Upload and index a document (PDF, DOCX, TXT)
GET    /api/documents                 List all documents (paginated)
DELETE /api/documents/{id}            Delete a document and all its vectors
GET    /api/documents/search?q=...    Semantic search across indexed documents
```

### Chats

```
POST   /api/chats                     Start a new session or continue an existing one
GET    /api/chats                     List all chat sessions
GET    /api/chats/{sessionId}         Load a session with all messages
PATCH  /api/chats/{sessionId}         Rename a session
DELETE /api/chats/{sessionId}         Delete a session and all its messages
```

#### Start a new multi-document session

```http
POST /api/chats
Content-Type: application/json

{
  "documentIds": ["<id1>", "<id2>"],
  "question": "Compare the revenue figures in both reports."
}
```

#### Continue an existing session

```http
POST /api/chats
Content-Type: application/json

{
  "sessionId": "<existingSessionId>",
  "question": "Which document mentioned the higher margin?"
}
```

#### Response shape

```json
{
  "sessionId": "...",
  "documentIds": ["...", "..."],
  "title": "Compare the revenue figures in both reports.",
  "messages": [
    { "role": "user",      "content": "Compare the revenue figures...", "createdAt": "..." },
    { "role": "assistant", "content": "Based on the documents, Doc A shows...", "createdAt": "..." }
  ]
}
```

---

## Project Structure

```
doc-intelligence/
├── frontend/                          # React 18 + TypeScript (Vite)
│   └── src/
│       ├── components/
│       │   ├── ChatPanel.tsx          # Multi-doc picker, message bubbles, session state
│       │   ├── ChatHistoryPanel.tsx   # Sidebar: rename, delete, session list
│       │   ├── DocumentList.tsx       # Document table with status polling + delete
│       │   ├── SearchPanel.tsx        # Semantic search UI
│       │   └── UploadPanel.tsx        # Drag-and-drop upload
│       ├── api/client.ts              # Typed fetch wrapper for all API calls
│       └── types/index.ts             # DTOs mirrored from the backend
│
└── src/
    ├── DocIntelligence.Domain/
    │   └── Entities/                  # Document, DocumentChunk, ChatSession,
    │                                  # ChatMessage, ChatSessionDocument
    │
    ├── DocIntelligence.Application/
    │   ├── Commands/                  # UploadDocument, ChatWithDocument,
    │   │                              # DeleteDocument, DeleteChatSession,
    │   │                              # RenameChatSession
    │   ├── Queries/                   # GetDocuments, SearchDocument,
    │   │                              # GetChatHistory, GetChatSession
    │   ├── Interfaces/                # All service + repository contracts
    │   └── DTOs/                      # Request/response shapes
    │
    ├── DocIntelligence.Infrastructure/
    │   ├── AI/                        # EmbeddingService, RagService,
    │   │                              # HuggingFaceEmbeddingGenerationService
    │   ├── Parsing/                   # DocumentParserService, ChunkingService
    │   ├── Persistence/               # AppDbContext, repositories, EF migrations
    │   └── VectorStore/               # QdrantVectorStoreService
    │
    ├── DocIntelligence.API/
    │   ├── Controllers/               # DocumentsController, ChatsController,
    │   │                              # ChatController (single-doc convenience)
    │   ├── Middleware/                # GlobalExceptionMiddleware
    │   └── wwwroot/                   # Built React SPA (served by ASP.NET Core)
    │
    └── tests/
        └── DocIntelligence.Tests/
            └── Unit/                  # ChunkingServiceTests,
                                       # UploadDocumentCommandTests
```

---

## Docker Operations

```bash
# Start all services
docker compose up -d

# Rebuild the API after a code change (SQL Server + Qdrant untouched)
docker compose up -d --build --no-deps api

# View API logs
docker compose logs -f api

# Full reset (deletes all data volumes)
docker compose down -v
```

---

## Running Tests

```bash
dotnet test
```

6 unit tests covering the chunking service and upload command handler. All external dependencies are mocked via interfaces.

---

## Roadmap

- [ ] **Streaming responses** — `IAsyncEnumerable<string>` for token-by-token chat streaming
- [ ] **Background indexing** — move embedding pipeline off the request thread (Hangfire / channels)
- [ ] **Exact tokenizer** — replace whitespace chunker with `Microsoft.ML.Tokenizers.TiktokenTokenizer`
- [ ] **Auth** — JWT / API key middleware
- [ ] **OCR** — Tesseract layer for scanned PDFs
- [ ] **Rate limiting** — `AspNetCoreRateLimit`

---

## License

MIT

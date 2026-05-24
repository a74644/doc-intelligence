import type {
  ChatHistoryItemDto,
  ChatSessionDto,
  DocumentListDto,
  SearchResultDto,
  UploadResultDto,
} from '../types'

const BASE = '/api'

async function handleResponse<T>(resPromise: Promise<Response>): Promise<T> {
  const res = await resPromise
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText, statusCode: res.status }))
    throw err
  }
  // 204 No Content (e.g. PATCH rename) has no body — return undefined without calling res.json()
  if (res.status === 204) return undefined as T
  return res.json() as Promise<T>
}

export const api = {
  /** Upload a PDF, DOCX, or TXT file */
  upload: (file: File): Promise<UploadResultDto> => {
    const form = new FormData()
    form.append('file', file)
    return handleResponse(fetch(`${BASE}/documents/upload`, { method: 'POST', body: form }))
  },

  /** List all documents (paginated) */
  getDocuments: (page = 1, pageSize = 50): Promise<DocumentListDto> =>
    handleResponse(fetch(`${BASE}/documents?page=${page}&pageSize=${pageSize}`)),

  /**
   * Semantic search across documents.
   * minScore = 0.15 is appropriate for all-MiniLM-L6-v2 (scores 0.0–0.5),
   * not the broken 0.70 default exposed by the backend query record.
   */
  search: (q: string, documentId?: string, topK = 5, minScore = 0.15): Promise<SearchResultDto[]> => {
    const params = new URLSearchParams({ q, topK: String(topK), minScore: String(minScore) })
    if (documentId) params.set('documentId', documentId)
    return handleResponse(fetch(`${BASE}/documents/search?${params}`))
  },

  /**
   * Ask a question across one or more indexed documents.
   * - New session: pass documentIds (1+), omit sessionId
   * - Continue session: pass sessionId, omit documentIds (session owns its docs)
   */
  chat: (
    documentIds: string[],
    question: string,
    sessionId?: string,
  ): Promise<ChatSessionDto> =>
    handleResponse(
      fetch(`${BASE}/chats`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          documentIds: sessionId ? null : documentIds,
          sessionId:   sessionId ?? null,
          question,
        }),
      }),
    ),

  /** List all chat sessions (optionally filtered to those containing a document) */
  getChatHistory: (documentId?: string): Promise<ChatHistoryItemDto[]> => {
    const params = documentId ? `?documentId=${documentId}` : ''
    return handleResponse(fetch(`${BASE}/chats${params}`))
  },

  /** Load a single session with all its messages */
  getSession: (sessionId: string): Promise<ChatSessionDto> =>
    handleResponse(fetch(`${BASE}/chats/${sessionId}`)),

  /** Rename a chat session */
  renameChat: (sessionId: string, title: string): Promise<void> =>
    handleResponse(
      fetch(`${BASE}/chats/${sessionId}`, {
        method: 'PATCH',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ title }),
      }),
    ),

  /** Permanently delete a document and all its vectors */
  deleteDocument: (id: string): Promise<void> =>
    handleResponse(fetch(`${BASE}/documents/${id}`, { method: 'DELETE' })),

  /** Permanently delete a chat session and all its messages */
  deleteSession: (sessionId: string): Promise<void> =>
    handleResponse(fetch(`${BASE}/chats/${sessionId}`, { method: 'DELETE' })),
}

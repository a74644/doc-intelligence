// Mirror of backend DTOs (DocIntelligence.Application.DTOs)

export type DocumentStatus = 'Pending' | 'Processing' | 'Indexed' | 'Failed'

export interface DocumentDto {
  id: string
  fileName: string
  contentType: string
  fileSizeBytes: number
  status: DocumentStatus
  totalChunks: number
  createdAt: string
  indexedAt: string | null
  errorMessage: string | null
}

export interface DocumentListDto {
  items: DocumentDto[]
  totalCount: number
  page: number
  pageSize: number
}

export interface SearchResultDto {
  chunkId: string
  documentId: string
  documentName: string
  content: string
  relevanceScore: number
}

export interface ChatMessageDto {
  role: 'user' | 'assistant'
  content: string
  createdAt: string
}

export interface ChatSessionDto {
  sessionId: string
  documentIds: string[]   // ← multi-document: list of all attached doc IDs
  title: string | null
  messages: ChatMessageDto[]
}

export interface ChatHistoryItemDto {
  sessionId: string
  documentIds: string[]
  documentNames: string[]   // parallel list of file names
  title: string | null
  createdAt: string
  messageCount: number
  lastMessageAt: string | null
}

export interface UploadResultDto {
  documentId: string
  status: string
}

export interface ApiError {
  error: string
  statusCode: number
}

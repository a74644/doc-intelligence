import { useCallback, useEffect, useRef, useState } from 'react'
import { api } from '../api/client'
import type { DocumentDto, DocumentStatus } from '../types'
import { Trash2 } from 'lucide-react'

const STATUS_BADGE: Record<DocumentStatus, string> = {
  Pending:    'bg-gray-100 text-gray-600',
  Processing: 'bg-yellow-100 text-yellow-700',
  Indexed:    'bg-green-100 text-green-700',
  Failed:     'bg-red-100 text-red-700',
}

const STATUS_ICON: Record<DocumentStatus, string> = {
  Pending:    '⏳',
  Processing: '⚙️',
  Indexed:    '✓',
  Failed:     '✗',
}

function formatDate(iso: string) {
  return new Date(iso).toLocaleString(undefined, {
    month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit',
  })
}

function formatBytes(bytes: number) {
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

interface Props {
  onChatWithDoc: (documentId: string) => void
  refreshTrigger?: number
}

export default function DocumentList({ onChatWithDoc, refreshTrigger }: Props) {
  const [docs,     setDocs]     = useState<DocumentDto[]>([])
  const [loading,  setLoading]  = useState(true)
  const [error,    setError]    = useState<string | null>(null)
  const [deleting, setDeleting] = useState<string | null>(null)   // id currently being deleted
  const pollTimer = useRef<ReturnType<typeof setTimeout> | null>(null)

  const fetchDocs = useCallback(async () => {
    try {
      const res = await api.getDocuments(1, 50)
      setDocs(res.items)
      setError(null)
      const hasActive = res.items.some(d => d.status === 'Pending' || d.status === 'Processing')
      if (hasActive) pollTimer.current = setTimeout(fetchDocs, 5000)
    } catch {
      setError('Failed to load documents. Is the API running?')
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    setLoading(true)
    fetchDocs()
    return () => { if (pollTimer.current) clearTimeout(pollTimer.current) }
  }, [fetchDocs, refreshTrigger])

  const handleRefresh = () => {
    if (pollTimer.current) clearTimeout(pollTimer.current)
    setLoading(true)
    fetchDocs()
  }

  const handleDelete = async (doc: DocumentDto) => {
    if (!confirm(`Delete "${doc.fileName}"?\n\nThis will also remove all its chunks and vector embeddings. This cannot be undone.`))
      return

    setDeleting(doc.id)
    try {
      await api.deleteDocument(doc.id)
      // Optimistic removal — no need to re-fetch
      setDocs(prev => prev.filter(d => d.id !== doc.id))
    } catch {
      setError(`Failed to delete "${doc.fileName}". Please try again.`)
    } finally {
      setDeleting(null)
    }
  }

  return (
    <div className="py-6 px-4">
      <div className="flex items-center justify-between mb-4">
        <div>
          <h2 className="text-xl font-semibold text-gray-800">Documents</h2>
          <p className="text-sm text-gray-500">
            {docs.length > 0 ? `${docs.length} document${docs.length !== 1 ? 's' : ''}` : 'No documents yet'}
          </p>
        </div>
        <button
          onClick={handleRefresh}
          className="flex items-center gap-1.5 text-sm text-indigo-600 hover:text-indigo-800 font-medium"
        >
          <svg className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2}
              d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
          </svg>
          Refresh
        </button>
      </div>

      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700 mb-4">
          {error}
        </div>
      )}

      {loading && docs.length === 0 ? (
        <div className="flex justify-center py-16 text-gray-400 text-sm">Loading…</div>
      ) : docs.length === 0 ? (
        <div className="text-center py-16">
          <div className="text-5xl mb-3">📂</div>
          <p className="text-gray-500 text-sm">No documents uploaded yet.</p>
          <p className="text-gray-400 text-xs mt-1">Go to the Upload tab to add your first document.</p>
        </div>
      ) : (
        <div className="rounded-xl border border-gray-200 overflow-hidden bg-white">
          <table className="w-full text-sm">
            <thead className="bg-gray-50 border-b border-gray-200">
              <tr>
                <th className="text-left px-4 py-3 font-medium text-gray-600">File</th>
                <th className="text-left px-4 py-3 font-medium text-gray-600">Status</th>
                <th className="text-left px-4 py-3 font-medium text-gray-600 hidden sm:table-cell">Chunks</th>
                <th className="text-left px-4 py-3 font-medium text-gray-600 hidden md:table-cell">Uploaded</th>
                <th className="px-4 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {docs.map(doc => {
                const isDeleting = deleting === doc.id
                return (
                  <tr key={doc.id} className={`transition-colors ${isDeleting ? 'opacity-40' : 'hover:bg-gray-50'}`}>
                    <td className="px-4 py-3">
                      <p className="font-medium text-gray-800 truncate max-w-[200px]" title={doc.fileName}>
                        {doc.fileName}
                      </p>
                      <p className="text-xs text-gray-400">{formatBytes(doc.fileSizeBytes)}</p>
                    </td>
                    <td className="px-4 py-3">
                      <span className={`inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-xs font-medium ${STATUS_BADGE[doc.status]}`}>
                        {STATUS_ICON[doc.status]} {doc.status}
                      </span>
                      {doc.status === 'Failed' && doc.errorMessage && (
                        <p className="text-xs text-red-500 mt-1 max-w-[180px] truncate" title={doc.errorMessage}>
                          {doc.errorMessage}
                        </p>
                      )}
                    </td>
                    <td className="px-4 py-3 text-gray-600 hidden sm:table-cell">
                      {doc.status === 'Indexed' ? doc.totalChunks : '—'}
                    </td>
                    <td className="px-4 py-3 text-gray-500 hidden md:table-cell">
                      {formatDate(doc.createdAt)}
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex items-center justify-end gap-2">
                        {doc.status === 'Indexed' && (
                          <button
                            onClick={() => onChatWithDoc(doc.id)}
                            disabled={isDeleting}
                            className="px-3 py-1 rounded-md bg-indigo-50 text-indigo-700 text-xs font-medium hover:bg-indigo-100 transition-colors disabled:opacity-40"
                          >
                            Chat →
                          </button>
                        )}
                        <button
                          onClick={() => handleDelete(doc)}
                          disabled={isDeleting}
                          title="Delete document"
                          className="p-1.5 rounded-md text-gray-400 hover:text-red-600 hover:bg-red-50 transition-colors disabled:opacity-40 disabled:cursor-not-allowed"
                        >
                          {isDeleting
                            ? <span className="inline-block w-3.5 h-3.5 border-2 border-red-400 border-t-transparent rounded-full animate-spin" />
                            : <Trash2 className="w-3.5 h-3.5" />
                          }
                        </button>
                      </div>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}

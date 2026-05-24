import { useCallback, useEffect, useState } from 'react'
import { api } from './api/client'
import ChatPanel from './components/ChatPanel'
import DocumentList from './components/DocumentList'
import SearchPanel from './components/SearchPanel'
import UploadPanel from './components/UploadPanel'
import type { DocumentDto } from './types'

type Tab = 'upload' | 'documents' | 'chat' | 'search'

const TABS: { id: Tab; label: string; icon: string }[] = [
  { id: 'upload',    label: 'Upload',    icon: '⬆'  },
  { id: 'documents', label: 'Documents', icon: '📄' },
  { id: 'chat',      label: 'Chat',      icon: '💬' },
  { id: 'search',    label: 'Search',    icon: '🔍' },
]

export default function App() {
  const [tab,       setTab]       = useState<Tab>('upload')
  const [documents, setDocuments] = useState<DocumentDto[]>([])
  // Multi-document pre-selection: clicking "Chat →" in the docs list populates this
  const [chatDocIds,   setChatDocIds]   = useState<string[]>([])
  const [uploadTick, setUploadTick] = useState(0)

  const fetchDocs = useCallback(async () => {
    try {
      const res = await api.getDocuments(1, 50)
      setDocuments(res.items)
    } catch {
      // silent — DocumentList shows its own error state
    }
  }, [])

  useEffect(() => { fetchDocs() }, [fetchDocs])

  const handleUploaded = () => {
    setUploadTick(t => t + 1)
    fetchDocs()
  }

  /** Called when the user clicks "Chat →" next to a document row. */
  const handleChatWithDoc = (docId: string) => {
    setChatDocIds([docId])
    setTab('chat')
  }

  return (
    <div className="min-h-screen flex flex-col">
      {/* Header */}
      <header className="bg-white border-b border-gray-200 px-4 py-3 flex items-center justify-between">
        <div className="flex items-center gap-2">
          <span className="text-indigo-600 text-xl">🧠</span>
          <span className="font-semibold text-gray-900">DocIntelligence</span>
        </div>
        <a
          href="/swagger"
          target="_blank"
          rel="noopener noreferrer"
          className="text-xs text-gray-400 hover:text-indigo-600 transition-colors"
        >
          Swagger API →
        </a>
      </header>

      {/* Tab bar */}
      <nav className="bg-white border-b border-gray-200 px-4">
        <div className="flex gap-1">
          {TABS.map(t => (
            <button
              key={t.id}
              onClick={() => setTab(t.id)}
              className={`flex items-center gap-1.5 px-4 py-3 text-sm font-medium border-b-2 transition-colors -mb-px
                ${tab === t.id
                  ? 'border-indigo-600 text-indigo-700'
                  : 'border-transparent text-gray-500 hover:text-gray-700 hover:border-gray-300'}`}
            >
              <span className="text-base leading-none">{t.icon}</span>
              {t.label}
            </button>
          ))}
        </div>
      </nav>

      {/* Content */}
      <main className="flex-1 overflow-hidden flex flex-col">
        {tab === 'upload' && (
          <div className="overflow-y-auto flex-1">
            <UploadPanel onUploaded={handleUploaded} />
          </div>
        )}

        {tab === 'documents' && (
          <div className="overflow-y-auto flex-1 max-w-4xl w-full mx-auto">
            <DocumentList onChatWithDoc={handleChatWithDoc} refreshTrigger={uploadTick} />
          </div>
        )}

        {tab === 'chat' && (
          <div className="flex-1 flex flex-col overflow-hidden max-w-3xl w-full mx-auto">
            <ChatPanel documents={documents} initialDocumentIds={chatDocIds} />
          </div>
        )}

        {tab === 'search' && (
          <div className="overflow-y-auto flex-1 max-w-4xl w-full mx-auto">
            <SearchPanel documents={documents} />
          </div>
        )}
      </main>

      {/* Footer */}
      <footer className="bg-white border-t border-gray-100 px-4 py-2 text-center text-xs text-gray-400">
        DocIntelligence · RAG API powered by Semantic Kernel + Qdrant
      </footer>
    </div>
  )
}

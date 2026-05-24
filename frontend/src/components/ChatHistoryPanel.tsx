import { useEffect, useRef, useState } from 'react'
import { api } from '../api/client'
import type { ApiError, ChatHistoryItemDto } from '../types'
import { MessageSquare, Pencil, Check, X, Clock, Files, Loader2, Trash2 } from 'lucide-react'

// ─── helpers ─────────────────────────────────────────────────────────────────

function relativeTime(isoStr: string | null): string {
  if (!isoStr) return ''
  const diff  = Date.now() - new Date(isoStr).getTime()
  const mins  = Math.floor(diff / 60_000)
  const hours = Math.floor(diff / 3_600_000)
  const days  = Math.floor(diff / 86_400_000)
  if (mins  <  1) return 'just now'
  if (mins  < 60) return `${mins}m ago`
  if (hours < 24) return `${hours}h ago`
  if (days  <  7) return `${days}d ago`
  return new Date(isoStr).toLocaleDateString(undefined, { month: 'short', day: 'numeric' })
}

function sessionTitle(item: ChatHistoryItemDto): string {
  return item.title ?? 'Untitled conversation'
}

function docLabel(item: ChatHistoryItemDto): string {
  if (item.documentNames.length === 0) return 'Unknown'
  if (item.documentNames.length === 1) return item.documentNames[0]
  return `${item.documentNames[0]} +${item.documentNames.length - 1}`
}

// ─── Rename inline editor ─────────────────────────────────────────────────────

interface RenameEditorProps {
  initial:  string
  onSave:   (v: string) => void
  onCancel: () => void
}

function RenameEditor({ initial, onSave, onCancel }: RenameEditorProps) {
  const [value, setValue] = useState(initial)
  const ref = useRef<HTMLInputElement>(null)

  useEffect(() => { ref.current?.focus(); ref.current?.select() }, [])

  const commit = () => { const v = value.trim(); if (v) onSave(v) }

  return (
    <div className="flex items-center gap-1 w-full" onClick={e => e.stopPropagation()}>
      <input
        ref={ref}
        value={value}
        onChange={e => setValue(e.target.value)}
        onKeyDown={e => {
          if (e.key === 'Enter')  commit()
          if (e.key === 'Escape') onCancel()
        }}
        maxLength={200}
        className="flex-1 min-w-0 text-xs px-1.5 py-0.5 rounded border border-indigo-400 bg-white text-gray-800 focus:outline-none focus:ring-1 focus:ring-indigo-400"
      />
      <button onClick={commit}   className="shrink-0 p-0.5 rounded text-green-600 hover:bg-green-50"  title="Save"><Check className="w-3.5 h-3.5" /></button>
      <button onClick={onCancel} className="shrink-0 p-0.5 rounded text-gray-400 hover:bg-gray-100"   title="Cancel"><X className="w-3.5 h-3.5" /></button>
    </div>
  )
}

// ─── Single session row ───────────────────────────────────────────────────────

interface SessionRowProps {
  item:     ChatHistoryItemDto
  isActive: boolean
  onSelect: () => void
  onRenamed:     (item: ChatHistoryItemDto, newTitle: string) => void
  onDeleted:     (item: ChatHistoryItemDto) => void
  onActiveRenamed?: (newTitle: string) => void
}

function SessionRow({ item, isActive, onSelect, onRenamed, onDeleted, onActiveRenamed }: SessionRowProps) {
  const [renaming,  setRenaming]  = useState(false)
  const [saving,    setSaving]    = useState(false)
  const [deleting,  setDeleting]  = useState(false)

  const handleSave = async (title: string) => {
    setSaving(true)
    try {
      await api.renameChat(item.sessionId, title)
      onRenamed(item, title)
      if (isActive) onActiveRenamed?.(title)
    } catch {
      // silently ignore
    } finally {
      setSaving(false)
      setRenaming(false)
    }
  }

  const handleDelete = async (e: React.MouseEvent) => {
    e.stopPropagation()
    if (!confirm(`Delete "${sessionTitle(item)}"?\n\nAll messages will be permanently removed.`)) return

    setDeleting(true)
    try {
      await api.deleteSession(item.sessionId)
      onDeleted(item)
    } catch {
      setDeleting(false)   // restore — leave item in list if delete failed
    }
  }

  return (
    <div
      onClick={onSelect}
      className={`group relative flex items-start gap-2 px-3 py-2.5 rounded-xl cursor-pointer transition-all
        ${deleting ? 'opacity-40 pointer-events-none' : ''}
        ${isActive
          ? 'bg-indigo-50 border border-indigo-200'
          : 'hover:bg-gray-100 border border-transparent'
        }`}
    >
      {/* icon */}
      <div className={`shrink-0 mt-0.5 w-6 h-6 rounded-lg flex items-center justify-center
        ${isActive ? 'bg-indigo-100 text-indigo-600' : 'bg-gray-100 text-gray-400 group-hover:text-gray-500'}`}>
        {deleting
          ? <span className="w-3 h-3 border-2 border-current border-t-transparent rounded-full animate-spin" />
          : <MessageSquare className="w-3.5 h-3.5" />
        }
      </div>

      {/* body */}
      <div className="flex-1 min-w-0">
        {renaming ? (
          <RenameEditor
            initial={sessionTitle(item)}
            onSave={handleSave}
            onCancel={() => setRenaming(false)}
          />
        ) : (
          <>
            <p className={`text-xs font-medium leading-snug truncate
              ${isActive ? 'text-indigo-700' : 'text-gray-700'}`}>
              {saving ? <span className="italic opacity-60">Saving…</span> : sessionTitle(item)}
            </p>
            <div className="flex items-center gap-1.5 mt-0.5">
              <span className="text-[10px] text-gray-400 flex items-center gap-0.5 truncate max-w-[90px]"
                    title={item.documentNames.join(', ')}>
                <Files className="w-2.5 h-2.5 shrink-0" />
                <span className="truncate">{docLabel(item)}</span>
              </span>

              {item.messageCount > 0 && (
                <>
                  <span className="text-[10px] text-gray-300">·</span>
                  <span className="text-[10px] text-gray-400">
                    {item.messageCount / 2 | 0} msg{(item.messageCount / 2 | 0) !== 1 ? 's' : ''}
                  </span>
                </>
              )}

              <span className="text-[10px] text-gray-300">·</span>
              <span className="text-[10px] text-gray-400 flex items-center gap-0.5 shrink-0">
                <Clock className="w-2.5 h-2.5" />
                {relativeTime(item.lastMessageAt ?? item.createdAt)}
              </span>
            </div>

            {item.documentIds.length > 1 && (
              <span className="mt-1 inline-flex items-center gap-0.5 px-1.5 py-0.5 rounded-full bg-indigo-50 text-indigo-500 text-[9px] font-medium">
                <Files className="w-2.5 h-2.5" />
                {item.documentIds.length} docs
              </span>
            )}
          </>
        )}
      </div>

      {/* action buttons — shown on hover when not renaming */}
      {!renaming && !deleting && (
        <div className="shrink-0 mt-0.5 flex items-center gap-0.5 opacity-0 group-hover:opacity-100 transition-all">
          <button
            onClick={e => { e.stopPropagation(); setRenaming(true) }}
            title="Rename"
            className="p-1 rounded-lg hover:bg-indigo-100 text-gray-400 hover:text-indigo-600 transition-colors"
          >
            <Pencil className="w-3 h-3" />
          </button>
          <button
            onClick={handleDelete}
            title="Delete conversation"
            className="p-1 rounded-lg hover:bg-red-100 text-gray-400 hover:text-red-600 transition-colors"
          >
            <Trash2 className="w-3 h-3" />
          </button>
        </div>
      )}
    </div>
  )
}

// ─── Main panel ───────────────────────────────────────────────────────────────

interface Props {
  activeSessionId: string | undefined
  onSelectSession: (sessionId: string, documentIds: string[]) => void
  refreshTick: number
  onActiveSessionRenamed?: (newTitle: string) => void
  /** Called when the currently-active session is deleted so the chat can reset. */
  onActiveSessionDeleted?: () => void
}

export default function ChatHistoryPanel({
  activeSessionId,
  onSelectSession,
  refreshTick,
  onActiveSessionRenamed,
  onActiveSessionDeleted,
}: Props) {
  const [items,   setItems]   = useState<ChatHistoryItemDto[]>([])
  const [loading, setLoading] = useState(true)
  const [error,   setError]   = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    api.getChatHistory()
      .then(data  => { if (!cancelled) { setItems(data); setError(null) } })
      .catch((e: ApiError) => { if (!cancelled) setError(e?.error ?? 'Failed to load history') })
      .finally(()  => { if (!cancelled) setLoading(false) })
    return () => { cancelled = true }
  }, [refreshTick])

  const handleRenamed = (item: ChatHistoryItemDto, newTitle: string) => {
    setItems(prev => prev.map(i =>
      i.sessionId === item.sessionId ? { ...i, title: newTitle } : i
    ))
  }

  const handleDeleted = (item: ChatHistoryItemDto) => {
    setItems(prev => prev.filter(i => i.sessionId !== item.sessionId))
    if (item.sessionId === activeSessionId) onActiveSessionDeleted?.()
  }

  return (
    <div className="flex flex-col h-full bg-white border-r border-gray-200">
      <div className="px-3 py-3 border-b border-gray-100">
        <h2 className="text-xs font-semibold text-gray-500 uppercase tracking-wider">Chat History</h2>
      </div>

      <div className="flex-1 overflow-y-auto px-2 py-2 space-y-1">
        {loading && (
          <div className="flex items-center justify-center py-8 text-gray-400">
            <Loader2 className="w-4 h-4 animate-spin mr-2" />
            <span className="text-xs">Loading…</span>
          </div>
        )}

        {!loading && error && (
          <p className="text-xs text-red-500 px-2 py-4 text-center">{error}</p>
        )}

        {!loading && !error && items.length === 0 && (
          <div className="flex flex-col items-center justify-center py-10 gap-2 text-center">
            <MessageSquare className="w-8 h-8 text-gray-200" />
            <p className="text-xs text-gray-400">No conversations yet.<br />Start chatting to see history here.</p>
          </div>
        )}

        {!loading && !error && items.map(item => (
          <SessionRow
            key={item.sessionId}
            item={item}
            isActive={item.sessionId === activeSessionId}
            onSelect={() => onSelectSession(item.sessionId, item.documentIds)}
            onRenamed={handleRenamed}
            onDeleted={handleDeleted}
            onActiveRenamed={onActiveSessionRenamed}
          />
        ))}
      </div>
    </div>
  )
}

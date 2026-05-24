import { useEffect, useRef, useState } from 'react'
import ReactMarkdown from 'react-markdown'
import TextareaAutosize from 'react-textarea-autosize'
import remarkGfm from 'remark-gfm'
import { api } from '../api/client'
import type { ApiError, ChatMessageDto, DocumentDto } from '../types'
import {
  Bot,
  ChevronDown,
  Copy,
  Check,
  Send,
  RotateCcw,
  Files,
  PanelLeftOpen,
  PanelLeftClose,
  X,
  ChevronDown as Caret,
} from 'lucide-react'
import ChatHistoryPanel from './ChatHistoryPanel'

// ─── Markdown renderer ────────────────────────────────────────────────────────
function Markdown({ content }: { content: string }) {
  return (
    <ReactMarkdown
      remarkPlugins={[remarkGfm]}
      components={{
        p:          ({ children }) => <p className="mb-2 last:mb-0 leading-relaxed">{children}</p>,
        strong:     ({ children }) => <strong className="font-semibold">{children}</strong>,
        em:         ({ children }) => <em className="italic">{children}</em>,
        ul:         ({ children }) => <ul className="list-disc pl-4 mb-2 space-y-1">{children}</ul>,
        ol:         ({ children }) => <ol className="list-decimal pl-4 mb-2 space-y-1">{children}</ol>,
        li:         ({ children }) => <li className="leading-relaxed">{children}</li>,
        h1:         ({ children }) => <h1 className="text-base font-bold mb-2 mt-3 first:mt-0">{children}</h1>,
        h2:         ({ children }) => <h2 className="text-sm font-bold mb-2 mt-3 first:mt-0">{children}</h2>,
        h3:         ({ children }) => <h3 className="text-sm font-semibold mb-1 mt-2 first:mt-0">{children}</h3>,
        blockquote: ({ children }) => (
          <blockquote className="border-l-2 border-indigo-300 pl-3 text-gray-600 italic my-2">{children}</blockquote>
        ),
        pre:  ({ children }) => (
          <pre className="bg-gray-900 text-gray-100 rounded-lg p-3 overflow-x-auto text-xs font-mono my-2 leading-relaxed">
            {children}
          </pre>
        ),
        code: ({ children, className }) =>
          className
            ? <code className={className}>{children}</code>
            : <code className="bg-black/10 rounded px-1 py-0.5 text-[0.8em] font-mono">{children}</code>,
        a:    ({ href, children }) => (
          <a href={href} target="_blank" rel="noopener noreferrer" className="underline underline-offset-2 hover:opacity-80">
            {children}
          </a>
        ),
        hr:    () => <hr className="border-current opacity-20 my-3" />,
        table: ({ children }) => (
          <div className="overflow-x-auto my-2">
            <table className="text-xs border-collapse w-full">{children}</table>
          </div>
        ),
        th: ({ children }) => <th className="border border-current/20 px-2 py-1 font-semibold text-left">{children}</th>,
        td: ({ children }) => <td className="border border-current/20 px-2 py-1">{children}</td>,
      }}
    >
      {content}
    </ReactMarkdown>
  )
}

// ─── Copy button ──────────────────────────────────────────────────────────────
function CopyButton({ text }: { text: string }) {
  const [copied, setCopied] = useState(false)
  const copy = async () => {
    await navigator.clipboard.writeText(text)
    setCopied(true)
    setTimeout(() => setCopied(false), 2000)
  }
  return (
    <button
      onClick={copy}
      title="Copy message"
      className="opacity-0 group-hover:opacity-100 transition-opacity p-1 rounded hover:bg-black/10"
    >
      {copied
        ? <Check className="w-3.5 h-3.5 text-green-500" />
        : <Copy  className="w-3.5 h-3.5 text-gray-400" />
      }
    </button>
  )
}

// ─── Thinking indicator ───────────────────────────────────────────────────────
function ThinkingBubble() {
  return (
    <div className="flex gap-3 items-start">
      <div className="shrink-0 w-8 h-8 rounded-full bg-indigo-100 flex items-center justify-center ring-2 ring-white">
        <Bot className="w-4 h-4 text-indigo-600" />
      </div>
      <div className="bg-white border border-gray-200 rounded-2xl rounded-tl-sm shadow-sm px-4 py-3">
        <div className="flex gap-1.5 items-center h-4">
          <span className="w-1.5 h-1.5 bg-indigo-400 rounded-full animate-bounce [animation-delay:0ms]"   />
          <span className="w-1.5 h-1.5 bg-indigo-400 rounded-full animate-bounce [animation-delay:150ms]" />
          <span className="w-1.5 h-1.5 bg-indigo-400 rounded-full animate-bounce [animation-delay:300ms]" />
        </div>
      </div>
    </div>
  )
}

// ─── Single message bubble ────────────────────────────────────────────────────
function MessageBubble({ msg }: { msg: ChatMessageDto }) {
  const isUser = msg.role === 'user'
  const time   = new Date(msg.createdAt).toLocaleTimeString(undefined, { hour: '2-digit', minute: '2-digit' })

  return (
    <div className={`group flex gap-3 items-start ${isUser ? 'flex-row-reverse' : ''}`}>
      <div className={`shrink-0 w-8 h-8 rounded-full flex items-center justify-center ring-2 ring-white text-xs font-bold
        ${isUser ? 'bg-indigo-600 text-white' : 'bg-indigo-100 text-indigo-600'}`}>
        {isUser ? 'You' : <Bot className="w-4 h-4" />}
      </div>

      <div className={`max-w-[78%] flex flex-col gap-1 ${isUser ? 'items-end' : 'items-start'}`}>
        <div className={`relative rounded-2xl px-4 py-2.5 shadow-sm text-sm
          ${isUser
            ? 'bg-indigo-600 text-white rounded-tr-sm'
            : 'bg-white border border-gray-200 text-gray-800 rounded-tl-sm'
          }`}>
          {isUser
            ? <p className="whitespace-pre-wrap leading-relaxed">{msg.content}</p>
            : <Markdown content={msg.content} />
          }
        </div>
        <div className={`flex items-center gap-1 px-1 ${isUser ? 'flex-row-reverse' : ''}`}>
          <span className="text-[10px] text-gray-400">{time}</span>
          <CopyButton text={msg.content} />
        </div>
      </div>
    </div>
  )
}

// ─── Scroll-to-bottom button ──────────────────────────────────────────────────
function ScrollToBottomButton({ onClick }: { onClick: () => void }) {
  return (
    <button
      onClick={onClick}
      className="absolute bottom-4 right-4 w-8 h-8 rounded-full bg-white border border-gray-200 shadow-md flex items-center justify-center text-gray-500 hover:text-indigo-600 hover:border-indigo-300 transition-colors z-10"
    >
      <ChevronDown className="w-4 h-4" />
    </button>
  )
}

// ─── Empty state ──────────────────────────────────────────────────────────────
function EmptyState({ docNames }: { docNames: string[] }) {
  const starters = [
    'Summarise the key points.',
    'What are the main topics covered?',
    'Compare findings across documents.',
    'What conclusions or recommendations are made?',
  ]
  const label = docNames.length === 0
    ? 'the selected documents'
    : docNames.length === 1
      ? docNames[0]
      : `${docNames[0]} + ${docNames.length - 1} more`

  return (
    <div className="flex flex-col items-center justify-center h-full text-center px-6 py-10 gap-6">
      <div className="w-14 h-14 rounded-2xl bg-indigo-50 flex items-center justify-center">
        <Bot className="w-7 h-7 text-indigo-500" />
      </div>
      <div>
        <p className="font-semibold text-gray-800 text-base">Ask anything about</p>
        <p className="text-indigo-600 font-medium text-sm mt-0.5 flex items-center gap-1 justify-center">
          <Files className="w-3.5 h-3.5" /> {label}
        </p>
        <p className="text-xs text-gray-400 mt-1">
          {docNames.length > 1
            ? 'Answers are grounded in all selected documents.'
            : 'Answers are grounded solely in the document content.'}
        </p>
      </div>
      <div className="grid grid-cols-1 sm:grid-cols-2 gap-2 w-full max-w-sm">
        {starters.map((s) => (
          <div key={s} className="text-xs text-left bg-gray-50 border border-gray-200 rounded-xl px-3 py-2 text-gray-600 leading-snug">
            {s}
          </div>
        ))}
      </div>
    </div>
  )
}

// ─── Multi-document picker ────────────────────────────────────────────────────
interface DocPickerProps {
  indexedDocs: DocumentDto[]
  selectedIds: string[]
  onChange: (ids: string[]) => void
  disabled: boolean
}

function DocPicker({ indexedDocs, selectedIds, onChange, disabled }: DocPickerProps) {
  const [open, setOpen] = useState(false)
  const ref  = useRef<HTMLDivElement>(null)

  // Close on outside click
  useEffect(() => {
    if (!open) return
    const handler = (e: MouseEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false)
    }
    document.addEventListener('mousedown', handler)
    return () => document.removeEventListener('mousedown', handler)
  }, [open])

  const toggle = (id: string) => {
    onChange(
      selectedIds.includes(id)
        ? selectedIds.filter(x => x !== id)
        : [...selectedIds, id]
    )
  }

  const label =
    selectedIds.length === 0   ? 'Select documents…' :
    selectedIds.length === 1   ? (indexedDocs.find(d => d.id === selectedIds[0])?.fileName ?? '1 document') :
    `${selectedIds.length} documents selected`

  return (
    <div ref={ref} className="relative flex-1 min-w-0">
      <button
        onClick={() => !disabled && setOpen(o => !o)}
        disabled={disabled}
        className={`w-full flex items-center gap-1.5 text-sm text-left bg-transparent focus:outline-none
          ${disabled ? 'cursor-not-allowed opacity-50' : 'cursor-pointer'}
          ${selectedIds.length === 0 ? 'text-gray-400' : 'text-gray-800 font-medium'}`}
      >
        <span className="flex-1 truncate">{label}</span>
        <Caret className={`shrink-0 w-3.5 h-3.5 text-gray-400 transition-transform ${open ? 'rotate-180' : ''}`} />
      </button>

      {open && (
        <div className="absolute top-full left-0 mt-1 z-50 w-72 bg-white border border-gray-200 rounded-xl shadow-lg overflow-hidden">
          <div className="px-3 py-2 border-b border-gray-100 flex items-center justify-between">
            <span className="text-xs font-semibold text-gray-500 uppercase tracking-wide">
              Indexed documents
            </span>
            {selectedIds.length > 0 && (
              <button
                onClick={() => onChange([])}
                className="text-[10px] text-red-400 hover:text-red-600"
              >
                Clear all
              </button>
            )}
          </div>

          {indexedDocs.length === 0 ? (
            <p className="px-3 py-4 text-xs text-gray-400 text-center italic">
              No indexed documents — upload one first.
            </p>
          ) : (
            <ul className="max-h-60 overflow-y-auto py-1">
              {indexedDocs.map(doc => {
                const checked = selectedIds.includes(doc.id)
                return (
                  <li key={doc.id}>
                    <label className={`flex items-center gap-2.5 px-3 py-2 cursor-pointer transition-colors
                      ${checked ? 'bg-indigo-50' : 'hover:bg-gray-50'}`}>
                      <input
                        type="checkbox"
                        checked={checked}
                        onChange={() => toggle(doc.id)}
                        className="w-3.5 h-3.5 rounded border-gray-300 text-indigo-600 focus:ring-indigo-500 focus:ring-offset-0"
                      />
                      <span className={`text-xs truncate leading-snug ${checked ? 'text-indigo-700 font-medium' : 'text-gray-700'}`}>
                        {doc.fileName}
                      </span>
                    </label>
                  </li>
                )
              })}
            </ul>
          )}
        </div>
      )}
    </div>
  )
}

// ─── Selected doc chips ───────────────────────────────────────────────────────
interface ChipsProps {
  ids: string[]
  docs: DocumentDto[]
  onRemove: (id: string) => void
  disabled: boolean
}

function SelectedDocChips({ ids, docs, onRemove, disabled }: ChipsProps) {
  if (ids.length === 0) return null
  return (
    <div className="flex flex-wrap gap-1 px-4 pt-2 pb-1 bg-white border-b border-gray-100">
      {ids.map(id => {
        const doc = docs.find(d => d.id === id)
        return (
          <span
            key={id}
            className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-indigo-100 text-indigo-700 text-[11px] font-medium"
          >
            {doc?.fileName ?? id.slice(0, 8)}
            {!disabled && (
              <button
                onClick={() => onRemove(id)}
                className="ml-0.5 hover:text-indigo-900 transition-colors"
                title="Remove document"
              >
                <X className="w-3 h-3" />
              </button>
            )}
          </span>
        )
      })}
    </div>
  )
}

// ─── Main component ───────────────────────────────────────────────────────────
interface Props {
  documents: DocumentDto[]
  initialDocumentIds?: string[]
}

export default function ChatPanel({ documents, initialDocumentIds }: Props) {
  const indexedDocs = documents.filter(d => d.status === 'Indexed')

  const [selectedDocIds,  setSelectedDocIds]  = useState<string[]>(initialDocumentIds ?? [])
  const [sessionId,       setSessionId]       = useState<string | undefined>(undefined)
  const [sessionTitle,    setSessionTitle]    = useState<string | null>(null)
  const [sessionDocIds,   setSessionDocIds]   = useState<string[]>([]) // docs locked to active session
  const [messages,        setMessages]        = useState<ChatMessageDto[]>([])
  const [question,        setQuestion]        = useState('')
  const [thinking,        setThinking]        = useState(false)
  const [error,           setError]           = useState<string | null>(null)
  const [showScrollBtn,   setShowScrollBtn]   = useState(false)
  const [historyOpen,     setHistoryOpen]     = useState(true)
  const [historyTick,     setHistoryTick]     = useState(0)
  const [loadingSession,  setLoadingSession]  = useState(false)

  const scrollAreaRef = useRef<HTMLDivElement>(null)
  const bottomRef     = useRef<HTMLDivElement>(null)
  const inputRef      = useRef<HTMLTextAreaElement>(null)

  // Sync when parent pushes new doc IDs (click "Chat →" from documents tab)
  useEffect(() => {
    if (initialDocumentIds && initialDocumentIds.length > 0) {
      setSelectedDocIds(initialDocumentIds)
      resetSession()
    }
  }, [initialDocumentIds]) // eslint-disable-line

  // Scroll to bottom on new messages
  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' })
  }, [messages, thinking])

  const onScroll = () => {
    const el = scrollAreaRef.current
    if (!el) return
    setShowScrollBtn(el.scrollHeight - el.scrollTop - el.clientHeight > 120)
  }

  const scrollToBottom = () => bottomRef.current?.scrollIntoView({ behavior: 'smooth' })

  const resetSession = () => {
    setSessionId(undefined)
    setSessionTitle(null)
    setSessionDocIds([])
    setMessages([])
    setError(null)
  }

  /** Remove a doc from the picker (only when no active session) */
  const removeDoc = (id: string) => {
    setSelectedDocIds(prev => prev.filter(x => x !== id))
  }

  /** Called when the user clicks a session in the history sidebar. */
  const handleSelectSession = async (sid: string, _docIds: string[]) => {
    if (sid === sessionId) return
    setLoadingSession(true)
    setError(null)
    try {
      const session = await api.getSession(sid)
      setSessionId(session.sessionId)
      setSessionTitle(session.title)
      setSessionDocIds(session.documentIds)
      setSelectedDocIds(session.documentIds) // mirror into picker so it shows correct state
      setMessages([...session.messages])
    } catch (e) {
      setError((e as ApiError)?.error ?? 'Could not load session.')
    } finally {
      setLoadingSession(false)
    }
  }

  const sendMessage = async () => {
    const q         = question.trim()
    const docIds    = sessionId ? sessionDocIds : selectedDocIds
    if (!q || docIds.length === 0 || thinking) return

    setQuestion('')
    setError(null)
    setThinking(true)

    const optimistic: ChatMessageDto = {
      role:      'user',
      content:   q,
      createdAt: new Date().toISOString(),
    }
    setMessages(prev => [...prev, optimistic])

    const isNewSession = !sessionId

    try {
      const res = await api.chat(docIds, q, sessionId)
      setSessionId(res.sessionId)
      setSessionTitle(res.title)
      setSessionDocIds(res.documentIds)
      setMessages(res.messages)
      if (isNewSession) setHistoryTick(t => t + 1)
    } catch (err) {
      setError((err as ApiError)?.error ?? 'Something went wrong. Please try again.')
      setMessages(prev => prev.slice(0, -1))
    } finally {
      setThinking(false)
      setTimeout(() => inputRef.current?.focus(), 50)
    }
  }

  const handleKeyDown = (e: React.KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault()
      sendMessage()
    }
  }

  // Which doc IDs are "active" — session-locked when a session is open, picker selection otherwise
  const activeDocIds  = sessionId ? sessionDocIds : selectedDocIds
  const activeDocNames = activeDocIds
    .map(id => documents.find(d => d.id === id)?.fileName ?? id.slice(0, 8))

  const canSend = question.trim().length > 0 && activeDocIds.length > 0 && !thinking && !loadingSession

  return (
    <div className="flex h-full bg-gray-50 overflow-hidden">

      {/* ── History sidebar ── */}
      {historyOpen && (
        <div className="w-64 shrink-0 flex flex-col overflow-hidden">
          <ChatHistoryPanel
            activeSessionId={sessionId}
            onSelectSession={handleSelectSession}
            refreshTick={historyTick}
            onActiveSessionRenamed={(title) => setSessionTitle(title)}
            onActiveSessionDeleted={resetSession}
          />
        </div>
      )}

      {/* ── Main chat area ── */}
      <div className="flex flex-col flex-1 min-w-0 bg-gray-50">

        {/* ── Top bar ── */}
        <div className="bg-white border-b border-gray-200 shadow-sm">
          <div className="flex items-center gap-2 px-4 py-2.5">
            {/* toggle sidebar */}
            <button
              onClick={() => setHistoryOpen(o => !o)}
              title={historyOpen ? 'Hide history' : 'Show history'}
              className="shrink-0 p-1.5 rounded-lg text-gray-400 hover:text-indigo-600 hover:bg-indigo-50 transition-colors"
            >
              {historyOpen
                ? <PanelLeftClose className="w-4 h-4" />
                : <PanelLeftOpen  className="w-4 h-4" />
              }
            </button>

            <Files className="w-4 h-4 text-indigo-500 shrink-0" />

            {/* session title */}
            {sessionTitle && (
              <>
                <span className="text-xs text-gray-400 truncate max-w-[120px]" title={sessionTitle}>
                  {sessionTitle}
                </span>
                <span className="text-gray-200 text-xs">·</span>
              </>
            )}

            {/* Multi-document picker (disabled while a session is active) */}
            <DocPicker
              indexedDocs={indexedDocs}
              selectedIds={sessionId ? sessionDocIds : selectedDocIds}
              onChange={ids => { setSelectedDocIds(ids); resetSession() }}
              disabled={!!sessionId || loadingSession}
            />

            {/* New conversation button */}
            {(messages.length > 0 || sessionId) && (
              <button
                onClick={() => { resetSession(); setHistoryTick(t => t + 1) }}
                title="New conversation"
                className="shrink-0 p-1.5 rounded-lg text-gray-400 hover:text-indigo-600 hover:bg-indigo-50 transition-colors"
              >
                <RotateCcw className="w-4 h-4" />
              </button>
            )}
          </div>

          {/* Selected doc chips (shown below the top bar when ≥1 doc selected) */}
          <SelectedDocChips
            ids={sessionId ? sessionDocIds : selectedDocIds}
            docs={documents}
            onRemove={removeDoc}
            disabled={!!sessionId}
          />
        </div>

        {/* ── Message list ── */}
        <div
          ref={scrollAreaRef}
          onScroll={onScroll}
          className="flex-1 overflow-y-auto px-4 py-6 space-y-5 relative"
        >
          {loadingSession ? (
            <div className="flex items-center justify-center h-full text-gray-400 gap-2">
              <div className="w-4 h-4 border-2 border-indigo-400 border-t-transparent rounded-full animate-spin" />
              <span className="text-sm">Loading conversation…</span>
            </div>
          ) : messages.length === 0 && !thinking ? (
            <EmptyState docNames={activeDocNames} />
          ) : (
            messages.map((msg, i) => <MessageBubble key={i} msg={msg} />)
          )}

          {thinking && <ThinkingBubble />}

          {error && (
            <div className="flex items-start gap-2 bg-red-50 border border-red-200 text-red-700 text-sm rounded-xl px-4 py-3">
              <span className="shrink-0 mt-0.5">⚠</span>
              <span>{error}</span>
            </div>
          )}

          <div ref={bottomRef} />
          {showScrollBtn && <ScrollToBottomButton onClick={scrollToBottom} />}
        </div>

        {/* ── Input area ── */}
        <div className="border-t border-gray-200 bg-white px-4 py-3">
          <div className={`flex items-end gap-2 rounded-2xl border bg-gray-50 px-3 py-2 transition-shadow
            focus-within:bg-white focus-within:border-indigo-300 focus-within:shadow-[0_0_0_3px_rgba(99,102,241,0.12)]
            ${activeDocIds.length === 0 ? 'opacity-60' : ''}`}
          >
            <TextareaAutosize
              ref={inputRef}
              minRows={1}
              maxRows={6}
              value={question}
              onChange={e => setQuestion(e.target.value)}
              onKeyDown={handleKeyDown}
              placeholder={
                activeDocIds.length === 0
                  ? 'Select at least one document above'
                  : activeDocIds.length === 1
                    ? 'Ask a question… (Enter to send, Shift+Enter for newline)'
                    : `Ask across ${activeDocIds.length} documents… (Enter to send)`
              }
              disabled={activeDocIds.length === 0 || thinking || loadingSession}
              className="flex-1 resize-none bg-transparent text-sm text-gray-800 placeholder:text-gray-400 focus:outline-none py-1 disabled:cursor-not-allowed"
            />
            <button
              onClick={sendMessage}
              disabled={!canSend}
              className="shrink-0 mb-0.5 w-8 h-8 rounded-xl bg-indigo-600 text-white flex items-center justify-center
                hover:bg-indigo-700 disabled:opacity-40 disabled:cursor-not-allowed transition-all active:scale-95"
              aria-label="Send"
            >
              <Send className="w-3.5 h-3.5" />
            </button>
          </div>
          <p className="text-[10px] text-gray-400 mt-1.5 text-center">
            {activeDocIds.length > 1
              ? `Searching across ${activeDocIds.length} documents · Enter to send`
              : "Answers are based only on the document’s content · Enter to send"}
          </p>
        </div>
      </div>
    </div>
  )
}

import { useState } from 'react'
import { api } from '../api/client'
import type { ApiError, DocumentDto, SearchResultDto } from '../types'

const TOP_K_OPTIONS = [5, 10, 20]

interface Props {
  documents: DocumentDto[]
}

export default function SearchPanel({ documents }: Props) {
  const indexedDocs = documents.filter(d => d.status === 'Indexed')
  const [query, setQuery] = useState('')
  const [filterDocId, setFilterDocId] = useState<string>('')
  const [topK, setTopK] = useState(5)
  const [searching, setSearching] = useState(false)
  const [results, setResults] = useState<SearchResultDto[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  const handleSearch = async (e?: React.FormEvent) => {
    e?.preventDefault()
    const q = query.trim()
    if (!q) return
    setSearching(true)
    setError(null)
    setResults(null)
    try {
      const res = await api.search(q, filterDocId || undefined, topK)
      setResults(res)
    } catch (err) {
      const e = err as ApiError
      setError(e?.error ?? 'Search failed. Please try again.')
    } finally {
      setSearching(false)
    }
  }

  return (
    <div className="py-6 px-4">
      <h2 className="text-xl font-semibold text-gray-800 mb-1">Semantic Search</h2>
      <p className="text-sm text-gray-500 mb-5">Find relevant passages across your documents using natural language.</p>

      {/* Search form */}
      <form onSubmit={handleSearch} className="flex flex-col sm:flex-row gap-2 mb-4">
        <input
          type="text"
          value={query}
          onChange={e => setQuery(e.target.value)}
          placeholder="e.g. What is the refund policy?"
          className="flex-1 border border-gray-200 rounded-xl px-4 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-300"
        />
        <div className="flex gap-2">
          {/* Document filter */}
          <select
            value={filterDocId}
            onChange={e => setFilterDocId(e.target.value)}
            className="border border-gray-200 rounded-xl px-3 py-2.5 text-sm bg-white text-gray-700 focus:outline-none focus:ring-2 focus:ring-indigo-300"
          >
            <option value="">All documents</option>
            {indexedDocs.map(d => (
              <option key={d.id} value={d.id}>{d.fileName}</option>
            ))}
          </select>
          {/* Top-K selector */}
          <select
            value={topK}
            onChange={e => setTopK(Number(e.target.value))}
            className="border border-gray-200 rounded-xl px-3 py-2.5 text-sm bg-white text-gray-700 focus:outline-none focus:ring-2 focus:ring-indigo-300"
          >
            {TOP_K_OPTIONS.map(k => (
              <option key={k} value={k}>Top {k}</option>
            ))}
          </select>
          <button
            type="submit"
            disabled={!query.trim() || searching}
            className="px-5 py-2.5 rounded-xl bg-indigo-600 text-white text-sm font-medium hover:bg-indigo-700 disabled:opacity-40 disabled:cursor-not-allowed transition-colors flex items-center gap-2"
          >
            {searching ? (
              <svg className="animate-spin h-4 w-4" viewBox="0 0 24 24" fill="none">
                <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8z" />
              </svg>
            ) : (
              <svg viewBox="0 0 20 20" fill="currentColor" className="w-4 h-4">
                <path fillRule="evenodd" d="M9 3.5a5.5 5.5 0 100 11 5.5 5.5 0 000-11zM2 9a7 7 0 1112.452 4.391l3.328 3.329a.75.75 0 11-1.06 1.06l-3.329-3.328A7 7 0 012 9z" clipRule="evenodd" />
              </svg>
            )}
            Search
          </button>
        </div>
      </form>

      {/* Error */}
      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700 mb-4">
          {error}
        </div>
      )}

      {/* Results */}
      {results !== null && (
        <>
          <p className="text-sm text-gray-500 mb-3">
            {results.length === 0
              ? 'No results found. Try a different query or lower the minimum score.'
              : `${results.length} result${results.length !== 1 ? 's' : ''} found`}
          </p>
          <div className="space-y-3">
            {results.map((r) => {
              const scorePct = Math.round(r.relevanceScore * 100)
              const scoreColor =
                scorePct >= 40 ? 'bg-green-500' : scorePct >= 25 ? 'bg-yellow-500' : 'bg-gray-400'
              return (
                <div key={r.chunkId} className="rounded-xl border border-gray-200 bg-white p-4">
                  <div className="flex items-center justify-between mb-2">
                    <p className="text-xs font-medium text-indigo-700 truncate max-w-[60%]">{r.documentName}</p>
                    <div className="flex items-center gap-2">
                      <div className="w-20 h-1.5 rounded-full bg-gray-100 overflow-hidden">
                        <div
                          className={`h-full rounded-full transition-all ${scoreColor}`}
                          style={{ width: `${Math.min(scorePct * 2, 100)}%` }}
                        />
                      </div>
                      <span className="text-xs font-mono text-gray-500">{r.relevanceScore.toFixed(3)}</span>
                    </div>
                  </div>
                  <p className="text-sm text-gray-700 leading-relaxed line-clamp-4">{r.content}</p>
                </div>
              )
            })}
          </div>
        </>
      )}

      {/* Idle state */}
      {results === null && !searching && !error && (
        <div className="text-center py-16 text-gray-400">
          <div className="text-4xl mb-3">🔍</div>
          <p className="text-sm">Enter a query above to search across your documents.</p>
        </div>
      )}
    </div>
  )
}

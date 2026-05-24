import { useCallback, useRef, useState } from 'react'
import { api } from '../api/client'
import type { ApiError, UploadResultDto } from '../types'

const ALLOWED_TYPES = ['application/pdf', 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', 'text/plain']
const ALLOWED_LABEL = 'PDF, DOCX, or TXT'
const MAX_MB = 20

function formatBytes(bytes: number) {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

export default function UploadPanel({ onUploaded }: { onUploaded?: () => void }) {
  const [file, setFile] = useState<File | null>(null)
  const [dragging, setDragging] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [result, setResult] = useState<UploadResultDto | null>(null)
  const [error, setError] = useState<string | null>(null)
  const inputRef = useRef<HTMLInputElement>(null)

  const selectFile = useCallback((f: File) => {
    setResult(null)
    setError(null)
    if (!ALLOWED_TYPES.includes(f.type)) {
      setError(`Unsupported file type. Please upload a ${ALLOWED_LABEL} file.`)
      return
    }
    if (f.size > MAX_MB * 1024 * 1024) {
      setError(`File is too large (${formatBytes(f.size)}). Maximum size is ${MAX_MB} MB.`)
      return
    }
    setFile(f)
  }, [])

  const onDrop = useCallback(
    (e: React.DragEvent) => {
      e.preventDefault()
      setDragging(false)
      const dropped = e.dataTransfer.files[0]
      if (dropped) selectFile(dropped)
    },
    [selectFile],
  )

  const handleUpload = async () => {
    if (!file) return
    setUploading(true)
    setError(null)
    try {
      const res = await api.upload(file)
      setResult(res)
      setFile(null)
      onUploaded?.()
    } catch (err) {
      const e = err as ApiError
      setError(e?.error ?? 'Upload failed. Please try again.')
    } finally {
      setUploading(false)
    }
  }

  const reset = () => {
    setFile(null)
    setResult(null)
    setError(null)
  }

  return (
    <div className="max-w-xl mx-auto py-10 px-4">
      <h2 className="text-xl font-semibold text-gray-800 mb-1">Upload Document</h2>
      <p className="text-sm text-gray-500 mb-6">
        Supported formats: {ALLOWED_LABEL} · Max {MAX_MB} MB
      </p>

      {/* Success state */}
      {result && (
        <div className="rounded-xl border border-green-200 bg-green-50 p-5 mb-6">
          <div className="flex items-start gap-3">
            <span className="text-green-500 text-xl mt-0.5">✓</span>
            <div>
              <p className="font-medium text-green-800">Document uploaded successfully</p>
              <p className="text-sm text-green-700 mt-1">
                Status: <span className="font-mono">{result.status}</span>
              </p>
              <p className="text-xs text-green-600 font-mono mt-1 break-all">{result.documentId}</p>
              <p className="text-xs text-green-600 mt-2">
                The document is now being indexed. Switch to the <strong>Documents</strong> tab to see when it's ready.
              </p>
            </div>
          </div>
          <button
            onClick={reset}
            className="mt-4 text-sm text-green-700 underline hover:text-green-900"
          >
            Upload another document
          </button>
        </div>
      )}

      {/* Drop zone */}
      {!result && (
        <>
          <div
            onDragOver={(e) => { e.preventDefault(); setDragging(true) }}
            onDragLeave={() => setDragging(false)}
            onDrop={onDrop}
            onClick={() => inputRef.current?.click()}
            className={`relative flex flex-col items-center justify-center rounded-xl border-2 border-dashed p-10 cursor-pointer transition-colors
              ${dragging ? 'border-indigo-400 bg-indigo-50' : 'border-gray-300 bg-white hover:border-indigo-300 hover:bg-gray-50'}`}
          >
            <input
              ref={inputRef}
              type="file"
              accept=".pdf,.docx,.txt,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document,text/plain"
              className="hidden"
              onChange={(e) => { const f = e.target.files?.[0]; if (f) selectFile(f) }}
            />
            <div className="text-4xl mb-3 select-none">📄</div>
            <p className="text-sm font-medium text-gray-700">
              {dragging ? 'Drop it here' : 'Drag & drop your file here'}
            </p>
            <p className="text-xs text-gray-400 mt-1">or click to browse</p>
          </div>

          {/* Selected file preview */}
          {file && (
            <div className="mt-4 rounded-lg border border-gray-200 bg-white px-4 py-3 flex items-center justify-between">
              <div className="min-w-0">
                <p className="text-sm font-medium text-gray-800 truncate">{file.name}</p>
                <p className="text-xs text-gray-400">{formatBytes(file.size)}</p>
              </div>
              <button onClick={() => setFile(null)} className="ml-4 text-gray-400 hover:text-gray-600 text-lg leading-none" aria-label="Remove file">×</button>
            </div>
          )}

          {/* Error */}
          {error && (
            <div className="mt-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {error}
            </div>
          )}

          {/* Upload button */}
          <button
            onClick={handleUpload}
            disabled={!file || uploading}
            className="mt-5 w-full py-2.5 px-4 rounded-lg bg-indigo-600 text-white font-medium text-sm
              hover:bg-indigo-700 disabled:opacity-40 disabled:cursor-not-allowed transition-colors flex items-center justify-center gap-2"
          >
            {uploading ? (
              <>
                <svg className="animate-spin h-4 w-4" viewBox="0 0 24 24" fill="none">
                  <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                  <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8z" />
                </svg>
                Uploading & indexing…
              </>
            ) : (
              'Upload Document'
            )}
          </button>
        </>
      )}
    </div>
  )
}

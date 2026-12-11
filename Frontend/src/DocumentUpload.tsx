import { CircleCheck, FileText, LoaderCircle, Upload } from 'lucide-react'
import { useRef, useState } from 'react'
import type { SubmitEvent } from 'react'
import { uploadDocument, validateDocument } from './api'
import { Button } from './Button'

interface UploadResult {
  documentId: string
  fileName: string
  chunkCount: number
}

export function DocumentUpload() {
  const fileInput = useRef<HTMLInputElement>(null)
  const [uploading, setUploading] = useState(false)
  const [validationError, setValidationError] = useState('')
  const [requestError, setRequestError] = useState('')
  const [uploads, setUploads] = useState<UploadResult[]>([])
  const [status, setStatus] = useState('')

  async function handleUpload(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    if (uploading) return

    const form = event.currentTarget
    const input = fileInput.current
    const file = input?.files?.[0]
    if (!file) return

    const error = validateDocument(file)
    if (error) {
      setValidationError(error)
      input.focus()
      return
    }

    setUploading(true)
    setRequestError('')
    setStatus(`Indexing ${file.name}…`)
    try {
      const result = await uploadDocument(file)
      setUploads(current => [{ ...result, fileName: file.name }, ...current])
      setStatus(`Indexed ${file.name}.`)
      form.reset()
    } catch (error) {
      setRequestError((error as Error).message)
      setStatus('')
    } finally {
      setUploading(false)
    }
  }

  return (
    <aside className="documents-panel" aria-labelledby="documents-heading">
      <div className="section-icon"><FileText aria-hidden="true" size={22} /></div>
      <h2 id="documents-heading" className="mt-4 text-xl font-semibold">Documents</h2>
      <p className="mt-1.5 text-sm leading-relaxed text-muted">Upload a document to make its passages searchable.</p>
      <form className="mt-6" aria-labelledby="documents-heading" action="/api/documents" method="post"
        encType="multipart/form-data" onSubmit={handleUpload}>
        <label className="field-label" htmlFor="document">Document file</label>
        <input
          className="file-field" ref={fileInput} id="document" name="file" type="file"
          accept=".txt,.pdf,text/plain,application/pdf"
          required disabled={uploading} aria-describedby="document-hint document-error"
          aria-invalid={Boolean(validationError)}
          onChange={() => { setValidationError(''); setRequestError(''); setStatus('') }}
        />
        <p className="mt-2 text-sm text-muted" id="document-hint">
          UTF-8 text (.txt) up to 64 KiB or PDF with selectable text (.pdf) up to 5 MiB.
        </p>
        <p className="error-text" id="document-error" role="alert">{validationError || requestError}</p>
        <Button className="mt-4 w-full sm:w-auto" type="submit" variant="tonal" disabled={uploading}>
          {uploading ? <LoaderCircle className="motion-safe:animate-spin" size={18} aria-hidden="true" /> : <Upload size={18} aria-hidden="true" />}
          {uploading ? 'Indexing…' : 'Upload file'}
        </Button>
        <p className="sr-only" role="status">{status}</p>
      </form>
      {uploads.length > 0 && (
        <div className="upload-history">
          <h3 className="text-sm font-semibold">Uploaded on this page</h3>
          <ul className="mt-3 space-y-2" role="list">
            {uploads.map(({ documentId, fileName, chunkCount }) => (
              <li key={documentId} className="upload-row">
                <CircleCheck size={18} aria-hidden="true" className="shrink-0 text-success" />
                <div className="min-w-0">
                  <p className="break-all text-sm font-semibold">{fileName}</p>
                  <p className="text-sm text-muted">{chunkCount} {chunkCount === 1 ? 'passage' : 'passages'} indexed</p>
                </div>
              </li>
            ))}
          </ul>
        </div>
      )}
    </aside>
  )
}

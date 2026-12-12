import { ArrowUpRight, Files, FileText, LoaderCircle, MessageCircle, Quote } from 'lucide-react'
import { useRef, useState } from 'react'
import type { SubmitEvent } from 'react'
import { askQuestion, maxQuestionLength } from './api'
import type { Answer } from './api'
import { Button } from './Button'
import { DocumentUpload } from './DocumentUpload'

export function App() {
  const field = useRef<HTMLTextAreaElement>(null)
  const [question, setQuestion] = useState('')
  const [result, setResult] = useState<{ question: string; response: Answer }>()
  const [asking, setAsking] = useState(false)
  const [validationError, setValidationError] = useState('')
  const [requestError, setRequestError] = useState('')

  async function handleQuestion(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    if (asking) return

    const text = question.trim()
    if (!text) {
      setValidationError('Enter a question.')
      field.current?.focus()
      return
    }

    setAsking(true)
    setRequestError('')
    setResult(undefined)
    try {
      const response = await askQuestion(text)
      setResult({ question: text, response })
    } catch (error) {
      setRequestError((error as Error).message)
    } finally {
      setAsking(false)
    }
  }

  return (
    <>
      <header className="site-header">
        <div className="page-width flex min-h-18 items-center gap-3">
          <span className="brand-icon"><Files size={21} aria-hidden="true" /></span>
          <span className="text-xl font-semibold tracking-tight">Smart Archive</span>
        </div>
      </header>
      <main className="page-width">
        <div className="intro">
          <h1>Ask your documents</h1>
          <p className="mt-3 max-w-xl text-base leading-relaxed text-muted">
            Add a document, ask a question, and see the passage that supports the answer.
          </p>
        </div>
        <div className="workspace-grid">
          <DocumentUpload />
          <section className="question-panel" aria-labelledby="question-heading">
            <div className="flex items-center gap-3">
              <div className="section-icon"><MessageCircle aria-hidden="true" size={22} /></div>
              <h2 className="text-xl font-semibold" id="question-heading">Ask a question</h2>
            </div>
            <form className="mt-6" aria-labelledby="question-heading" action="/api/questions" method="post"
              onSubmit={handleQuestion}>
              <label className="field-label" htmlFor="question">Your question</label>
              <textarea
                className="question-field" id="question" name="question" ref={field} value={question} rows={4}
                placeholder="How much annual leave do employees get?"
                required maxLength={maxQuestionLength} readOnly={asking}
                aria-describedby="question-hint question-error" aria-invalid={Boolean(validationError)}
                onChange={event => { setQuestion(event.target.value); setValidationError(''); setRequestError('') }}
              />
              <div className="mt-3 flex flex-wrap items-center justify-between gap-3">
                <span className="text-sm tabular-nums text-muted" id="question-hint">
                  {question.length.toLocaleString()} / {maxQuestionLength.toLocaleString()} characters
                </span>
                <Button type="submit" disabled={asking}>
                  {asking ? 'Searching…' : 'Ask question'}
                  {asking ? <LoaderCircle className="motion-safe:animate-spin" aria-hidden="true" size={18} /> : <ArrowUpRight aria-hidden="true" size={19} />}
                </Button>
              </div>
              <p className="error-text" role="alert" id="question-error">{validationError || requestError}</p>
            </form>
            <div className="answer-panel">
              <h3 className="flex items-center gap-2.5 font-semibold">
                <Quote aria-hidden="true" size={19} className="text-primary" /> Answer
              </h3>
              <div role="status">
                {asking && <p className="mt-3 text-sm text-muted">Searching for a supporting passage…</p>}
                {!asking && !result && !requestError && (
                  <p className="mt-3 text-sm text-muted">Your answer and its source will appear here.</p>
                )}
                {result && (
                  <>
                    <p className="mt-3 text-sm break-words text-muted">{result.question}</p>
                    <p className="mt-2 whitespace-pre-wrap [overflow-wrap:anywhere]">{result.response.answer}</p>
                    {result.response.sources.length > 0 && (
                      <ul className="mt-4 flex flex-wrap gap-2" aria-label="Answer sources" role="list">
                        {result.response.sources.map(source => (
                          <li className="source" key={`${source.documentId}-${source.chunkNumber}`}>
                            <FileText aria-hidden="true" size={16} className="shrink-0" />
                            <span className="[overflow-wrap:anywhere]">{source.fileName} · Passage {source.chunkNumber}</span>
                          </li>
                        ))}
                      </ul>
                    )}
                  </>
                )}
              </div>
            </div>
          </section>
        </div>
      </main>
    </>
  )
}

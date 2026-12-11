export const maxFileBytes = 64 * 1024
const maxPdfFileBytes = 5 * 1024 * 1024
export const maxQuestionLength = 1000

interface IndexedDocument {
  documentId: string
  chunkCount: number
}

export interface Answer {
  answer: string
  sources: {
    documentId: string
    chunkNumber: number
    fileName: string
  }[]
}

interface ProblemDetails {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

export function validateDocument(file: File): string | undefined {
  if (/\.pdf$/i.test(file.name)) {
    if (file.size === 0) return 'Choose a PDF that is not empty.'
    if (file.size > maxPdfFileBytes) return 'Choose a PDF that is 5 MiB or smaller.'
    return
  }

  if (!/\.txt$/i.test(file.name)) return 'Choose a UTF-8 .txt file or a .pdf file.'
  if (file.size === 0) return 'Choose a file that contains text.'
  if (file.size > maxFileBytes) return 'Choose a text file that is 64 KiB or smaller.'
}

async function post<T>(path: string, body: BodyInit, contentType?: string): Promise<T> {
  let response: Response
  try {
    response = await fetch(path, {
      method: 'POST',
      body,
      headers: contentType ? { 'Content-Type': contentType } : undefined,
    })
  } catch {
    throw new Error('Could not reach the Docs API. Check that the backend is running and try again.')
  }

  if (!response.ok) {
    if (response.status >= 500) {
      throw new Error('The Docs API could not complete the request. Check the backend logs and try again.')
    }

    const problem: ProblemDetails | null = await response.json().catch(() => null)
    throw new Error(
      problem?.detail || Object.values(problem?.errors ?? {}).flat()[0] ||
      problem?.title || `The Docs API returned HTTP ${response.status}.`,
    )
  }

  try {
    return await response.json() as T
  } catch {
    throw new Error('The Docs API returned an unexpected response.')
  }
}

export function uploadDocument(file: File): Promise<IndexedDocument> {
  const body = new FormData()
  body.set('file', file)
  return post('/api/documents', body)
}

export function askQuestion(question: string): Promise<Answer> {
  return post('/api/questions', JSON.stringify({ question: question.trim() }), 'application/json')
}

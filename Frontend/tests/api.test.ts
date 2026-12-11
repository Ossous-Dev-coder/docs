import assert from 'node:assert/strict'
import { test } from 'node:test'
import { askQuestion, maxFileBytes, uploadDocument, validateDocument } from '../src/api.ts'

test('validates text file type, size, and empty uploads', () => {
  assert.equal(validateDocument(new File(['hello'], 'DOC.TXT')), undefined)
  assert.match(validateDocument(new File(['hello'], 'doc.docx'))!, /\.txt.*\.pdf/)
  assert.match(validateDocument(new File([], 'doc.txt'))!, /contains text/)
  assert.match(validateDocument(new File([new Uint8Array(maxFileBytes + 1)], 'doc.txt'))!, /64 KiB/)
})

test('validates the PDF file name and size', () => {
  const maxPdfBytes = 5 * 1024 * 1024
  assert.equal(validateDocument(new File([new Uint8Array(maxPdfBytes)], 'DOC.PDF')), undefined)
  assert.match(validateDocument(new File([], 'doc.pdf'))!, /empty/)
  assert.match(validateDocument(new File([new Uint8Array(maxPdfBytes + 1)], 'doc.pdf'))!, /5 MiB/)
})

test('posts a file as multipart form data', async ({ mock }) => {
  const file = new File(['%PDF-1.7'], 'doc.pdf', { type: 'application/pdf' })
  const result = { documentId: 'document-id', chunkCount: 1 }
  mock.method(globalThis, 'fetch', async (path: string, request: RequestInit) => {
    assert.equal(path, '/api/documents')
    assert.equal(request.method, 'POST')
    assert.equal(request.headers, undefined)
    assert.equal((request.body as FormData).get('file'), file)
    return Response.json(result, { status: 201 })
  })

  assert.deepEqual(await uploadDocument(file), result)
})

test('posts a trimmed question and preserves the source in the reply', async ({ mock }) => {
  const result = {
    answer: '20 days',
    sources: [{ documentId: 'document-id', fileName: 'leave.txt', chunkNumber: 1 }],
  }
  mock.method(globalThis, 'fetch', async (path: string, request: RequestInit) => {
    assert.equal(path, '/api/questions')
    assert.equal(request.method, 'POST')
    assert.deepEqual(request.headers, { 'Content-Type': 'application/json' })
    assert.deepEqual(JSON.parse(request.body as string), { question: 'How much leave?' })
    return Response.json(result)
  })

  assert.deepEqual(await askQuestion('  How much leave?  '), result)
})

test('surfaces problem details and handles unavailable API connections', async ({ mock }) => {
  const mockedFetch = mock.method(globalThis, 'fetch', async () =>
    Response.json({ detail: 'The file must contain valid UTF-8 text.' }, { status: 400 }),
  )
  await assert.rejects(uploadDocument(new File(['hello'], 'doc.txt')), /valid UTF-8/)
  mockedFetch.mock.mockImplementation(async () => { throw new TypeError('fetch failed') })
  await assert.rejects(askQuestion('What is in the document?'), /Could not reach the Docs API/)
})

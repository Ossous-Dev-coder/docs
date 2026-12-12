using SmartArchive.Data;
using SmartArchive.Models;

namespace SmartArchive.Services;

public sealed class DocumentIndexingService(OllamaEmbeddingClient embeddingClient, DocumentChunkRepository repository)
{
    private const int ChunkSize = 1000;
    private const int Overlap = 150;

    public async Task<(Guid DocumentId, int ChunkCount)> IndexAsync(
        string fileName, string text, CancellationToken cancellationToken)
    {
        var documentId = Guid.NewGuid();
        var chunks = new List<DocumentChunk>();
        // Overlap neighboring chunks so retrieval can retain context around a split.
        for (var start = 0; start < text.Length;)
        {
            var end = Math.Min(start + ChunkSize, text.Length);
            if (end < text.Length)
            {
                // Look for a word boundary near the end, falling back to a cut that preserves surrogate pairs.
                var boundary = text.LastIndexOfAny([' ', '\n', '\t'], end - 1, Overlap);
                if (boundary >= 0)
                    end = boundary + 1;
                else if (char.IsHighSurrogate(text[end - 1]))
                    end--;
            }

            var content = text[start..end].Trim();
            if (content.Length > 0)
                chunks.Add(new(documentId, chunks.Count + 1, fileName, content));
            if (end == text.Length)
                break;

            start = end - Overlap;
            // The overlap can land inside a UTF-16 surrogate pair independently of the end boundary.
            if (char.IsLowSurrogate(text[start]))
                start--;
        }

        var embeddings = new List<float[]>(chunks.Count);
        foreach (var batch in chunks.Chunk(16))
            embeddings.AddRange(await embeddingClient.EmbedAsync(
                batch.Select(chunk => chunk.Content).ToArray(), cancellationToken));

        await repository.SaveAsync(chunks, embeddings.ToArray(), embeddingClient.Model, cancellationToken);
        return (documentId, chunks.Count);
    }
}

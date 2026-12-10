using Docs.Data;
using Docs.Models;

namespace Docs.Services;

public sealed class DocumentIndexingService(OllamaEmbeddingClient embeddingClient, DocumentChunkRepository repository)
{
    private const int ChunkSize = 1000;
    private const int Overlap = 150;

    public async Task<(Guid DocumentId, int ChunkCount)> IndexAsync(
        string fileName, string text, CancellationToken cancellationToken)
    {
        var documentId = Guid.NewGuid();
        var chunks = new List<DocumentChunk>();
        for (var start = 0; start < text.Length;)
        {
            var end = Math.Min(start + ChunkSize, text.Length);
            if (end < text.Length)
            {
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

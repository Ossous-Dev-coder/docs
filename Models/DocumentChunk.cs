namespace Docs.Models;

public sealed record DocumentChunk(Guid DocumentId, int ChunkNumber, string FileName, string Content);

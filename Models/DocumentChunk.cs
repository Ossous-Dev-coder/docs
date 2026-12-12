namespace SmartArchive.Models;

/// <remarks>
/// Chunk numbers are one-based within a document. In a cited source, content can be
/// narrowed to the quoted excerpt while retaining the original chunk number.
/// </remarks>
public sealed record DocumentChunk(Guid DocumentId, int ChunkNumber, string FileName, string Content);

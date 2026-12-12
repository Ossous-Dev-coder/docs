namespace SmartArchive.Models;

/// <param name="Answer">A verified quote from the retrieved passages or a fallback message.</param>
/// <param name="Sources">The cited excerpt with its document and chunk identifiers. Empty when no quote is verified.</param>
public sealed record AskQuestionResponse(string Answer, IReadOnlyList<DocumentChunk> Sources);

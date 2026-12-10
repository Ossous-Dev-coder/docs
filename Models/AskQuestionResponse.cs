namespace Docs.Models;

public sealed record AskQuestionResponse(string Answer, IReadOnlyList<DocumentChunk> Sources);

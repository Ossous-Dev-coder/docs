using SmartArchive.Data;
using SmartArchive.Models;

namespace SmartArchive.Services;

public sealed class QuestionAnsweringService(
    OllamaEmbeddingClient embeddingClient, DocumentChunkRepository repository, IAnswerModelClient answerClient)
{
    public async Task<AskQuestionResponse> AskAsync(string question, CancellationToken cancellationToken)
    {
        var embeddings = await embeddingClient.EmbedAsync([question], cancellationToken);
        // Compare the question only with passages embedded by the same model.
        var passages = await repository.FindSimilarAsync(embeddings[0], embeddingClient.Model, cancellationToken);
        if (passages.Count > 0)
        {
            var selection = await answerClient.SelectAsync(question, passages, cancellationToken);
            if (selection is { Passage: > 0, Quote: { } quote } &&
                selection.Passage <= passages.Count && !string.IsNullOrWhiteSpace(quote))
            {
                var passage = passages[selection.Passage - 1];
                // Verify the model's quote against the retrieved passage before citing it.
                if (passage.Content.Contains(quote, StringComparison.Ordinal))
                    return new(quote, [passage with { Content = quote }]);
            }
        }

        return new("I couldn't find that information in the uploaded documents.", []);
    }
}

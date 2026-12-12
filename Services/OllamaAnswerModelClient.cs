using SmartArchive.Models;

namespace SmartArchive.Services;

public sealed class OllamaAnswerModelClient(
    HttpClient httpClient, IConfiguration configuration, ILogger<OllamaAnswerModelClient> logger) : IAnswerModelClient
{
    public async Task<AnswerSelection?> SelectAsync(
        string question, IReadOnlyList<DocumentChunk> chunks, CancellationToken cancellationToken)
    {
        var model = configuration["Ollama:AnswerModel"]
            ?? throw new InvalidOperationException("Configure Ollama:AnswerModel.");
        using var response = await httpClient.PostAsJsonAsync("api/chat", new
        {
            model,
            // The selection parser expects one complete JSON message.
            stream = false,
            format = "json",
            options = new { temperature = 0 },
            messages = AnswerSelectionJson.CreateMessages(question, chunks)
        }, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
        if (result?.Message?.Content is not { } content)
            throw new InvalidDataException("Ollama returned an incomplete chat response.");

        return AnswerSelectionJson.Parse(content, logger);
    }

    private sealed record ChatResponse(ChatMessage? Message);
    private sealed record ChatMessage(string? Content);
}

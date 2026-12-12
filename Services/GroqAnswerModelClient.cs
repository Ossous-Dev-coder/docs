using System.Net.Http.Headers;
using System.Net.Http.Json;
using SmartArchive.Models;

namespace SmartArchive.Services;

public sealed class GroqAnswerModelClient(
    HttpClient httpClient, IConfiguration configuration, ILogger<GroqAnswerModelClient> logger) : IAnswerModelClient
{
    public async Task<AnswerSelection?> SelectAsync(
        string question, IReadOnlyList<DocumentChunk> chunks, CancellationToken cancellationToken)
    {
        var model = configuration["Groq:Model"];
        if (string.IsNullOrWhiteSpace(model))
            throw new InvalidOperationException("Configure Groq:Model.");

        var apiKey = configuration["GROQ_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Configure GROQ_API_KEY.");

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(new
        {
            model,
            temperature = 0,
            // Request a JSON object for the shared answer-selection parser.
            response_format = new { type = "json_object" },
            messages = AnswerSelectionJson.CreateMessages(question, chunks)
        });

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
        if (result?.Choices?.FirstOrDefault()?.Message?.Content is not { } content)
            throw new InvalidDataException("Groq returned an incomplete chat response.");

        return AnswerSelectionJson.Parse(content, logger);
    }

    private sealed record ChatResponse(ChatChoice[]? Choices);
    private sealed record ChatChoice(ChatMessage? Message);
    private sealed record ChatMessage(string? Content);
}

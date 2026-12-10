namespace Docs.Services;

public sealed class OllamaEmbeddingClient(HttpClient httpClient, IConfiguration configuration)
{
    public string Model => configuration["Ollama:EmbeddingModel"]
        ?? throw new InvalidOperationException("Configure Ollama:EmbeddingModel.");

    public async Task<float[][]> EmbedAsync(string[] inputs, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "api/embed", new { model = Model, input = inputs, truncate = false }, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(cancellationToken);

        if (result?.Embeddings is not { Length: > 0 } embeddings || embeddings.Length != inputs.Length ||
            embeddings.Any(vector => vector is not { Length: > 0 } || vector.Length != embeddings[0].Length ||
                vector.Any(value => !float.IsFinite(value)) || vector.All(value => value == 0)))
        {
            throw new InvalidDataException("Ollama returned invalid embeddings.");
        }

        return embeddings;
    }

    private sealed record EmbeddingResponse(float[][] Embeddings);
}

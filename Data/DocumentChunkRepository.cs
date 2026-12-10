using Docs.Models;
using Npgsql;

namespace Docs.Data;

public sealed class DocumentChunkRepository(NpgsqlDataSource dataSource)
{
    public async Task SaveAsync(
        IReadOnlyList<DocumentChunk> chunks, float[][] embeddings, string model, CancellationToken cancellationToken)
    {

		if (chunks.Count != embeddings.Length)
		
			throw new ArgumentException("Each chunk must have exactly one embedding.", nameof(embeddings));
		

		await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var batch = new NpgsqlBatch(connection, transaction);

        for (var index = 0; index < chunks.Count; index++)
        {
            var chunk = chunks[index];
            var command = new NpgsqlBatchCommand("""
                INSERT INTO document_chunks (document_id, chunk_number, file_name, content, embedding_model, embedding)
                VALUES ($1, $2, $3, $4, $5, $6::vector)
                """);
            command.Parameters.Add(new() { Value = chunk.DocumentId });
            command.Parameters.Add(new() { Value = chunk.ChunkNumber });
            command.Parameters.Add(new() { Value = chunk.FileName });
            command.Parameters.Add(new() { Value = chunk.Content });
            command.Parameters.Add(new() { Value = model });
            command.Parameters.Add(new() { Value = embeddings[index] });
            batch.BatchCommands.Add(command);
        }

        await batch.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<List<DocumentChunk>> FindSimilarAsync(
        float[] embedding, string model, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT document_id, chunk_number, file_name, content
            FROM document_chunks
            WHERE embedding_model = $2
                AND 1 - (embedding <=> $1::vector) >= 0.7
            ORDER BY embedding <=> $1::vector
            LIMIT 5;
            """);
        command.Parameters.Add(new() { Value = embedding });
        command.Parameters.Add(new() { Value = model });

        var chunks = new List<DocumentChunk>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            chunks.Add(new(reader.GetGuid(0), reader.GetInt32(1), reader.GetString(2), reader.GetString(3)));

        return chunks;
    }
}

using Microsoft.EntityFrameworkCore;
using SpecSync.Domain.Entities;
using SpecSync.Domain.Interfaces;
using SpecSync.Infrastructure.Data;
using LangChain.Providers.OpenAI;
using UglyToad.PdfPig;
using Npgsql;

namespace SpecSync.Infrastructure.Services;

public class DocumentService : IDocumentService
{
    private readonly AppDbContext _context;
    private readonly OpenAiEmbeddingModel _embeddingModel;

    public DocumentService(AppDbContext context, OpenAiEmbeddingModel embeddingModel)
    {
        _context = context;
        _embeddingModel = embeddingModel;
    }

    public async Task<Guid> UploadDocumentAsync(Stream fileStream, string fileName)
    {
        // Read PDF
        string text;
        using (var document = PdfDocument.Open(fileStream))
        {
            text = string.Join(" ", document.GetPages().SelectMany(p => p.GetWords()).Select(w => w.Text));
        }

        // Split into chunks (1000 characters)
        var chunks = SplitIntoChunks(text, 1000);

        // Create document entity
        var documentEntity = new Document
        {
            Id = Guid.NewGuid(),
            FileName = fileName,
            UploadedAt = DateTime.UtcNow
        };

        _context.Documents.Add(documentEntity);
        await _context.SaveChangesAsync();

        // Process chunks and insert with vector conversion
        var connection = _context.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        for (int i = 0; i < chunks.Count; i++)
        {
            var chunk = chunks[i];
            
            // Generate embedding
            var embeddingResponse = await _embeddingModel.CreateEmbeddingsAsync(chunk);
            var embedding = embeddingResponse.Values.First().ToArray();
            var vectorString = "[" + string.Join(",", embedding.Select(f => f.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";

            // Insert chunk with vector conversion
            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO ""DocumentChunks"" (""Id"", ""DocumentId"", ""Content"", ""ChunkIndex"", ""Embedding"")
                VALUES (@id, @docId, @content, @index, @embedding::vector)";

            var idParam = new NpgsqlParameter("@id", NpgsqlTypes.NpgsqlDbType.Uuid) { Value = Guid.NewGuid() };
            var docIdParam = new NpgsqlParameter("@docId", NpgsqlTypes.NpgsqlDbType.Uuid) { Value = documentEntity.Id };
            var contentParam = new NpgsqlParameter("@content", NpgsqlTypes.NpgsqlDbType.Text) { Value = chunk };
            var indexParam = new NpgsqlParameter("@index", NpgsqlTypes.NpgsqlDbType.Integer) { Value = i };
            var embeddingParam = new NpgsqlParameter("@embedding", NpgsqlTypes.NpgsqlDbType.Text) { Value = vectorString };

            command.Parameters.Add(idParam);
            command.Parameters.Add(docIdParam);
            command.Parameters.Add(contentParam);
            command.Parameters.Add(indexParam);
            command.Parameters.Add(embeddingParam);

            await command.ExecuteNonQueryAsync();
        }

        return documentEntity.Id;
    }

    public async Task<List<DocumentChunk>> SearchSimilarChunksAsync(string query, int topK = 3)
    {
        // Generate query embedding
        var embeddingResponse = await _embeddingModel.CreateEmbeddingsAsync(query);
        var queryEmbedding = embeddingResponse.Values.First().ToArray();

        // Convert to PostgreSQL vector format
        var vectorString = "[" + string.Join(",", queryEmbedding.Select(f => f.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";

        // Use raw SQL for vector similarity search
        var connection = _context.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        //<=>: This represents the "Cosine Distance" operator in PostgreSQL. 
        // It calculates the mathematical distance between the Question Vector 
        // and the Document Chunk Vector.
        // LIMIT {topK}: We only care about the top 3 (or 10) closest matches.
        var chunks = new List<DocumentChunk>();
        using var command = connection.CreateCommand();
        command.CommandText = $@"
            SELECT ""Id"", ""DocumentId"", ""Content"", ""ChunkIndex"", ""Embedding""::text
            FROM ""DocumentChunks""
            ORDER BY ""Embedding"" <=> '{vectorString}'::vector
            LIMIT {topK}";

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            // Extract embedding from vector type - read as string
            var embeddingStr = reader.GetString(4).Trim('[', ']');
            
            var embedding = embeddingStr.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(float.Parse).ToArray();

            chunks.Add(new DocumentChunk
            {
                Id = reader.GetGuid(0),
                DocumentId = reader.GetGuid(1),
                Content = reader.GetString(2),
                ChunkIndex = reader.GetInt32(3),
                Embedding = embedding
            });
        }

        return chunks;
    }

    private List<string> SplitIntoChunks(string text, int chunkSize)
    {
        var chunks = new List<string>();
        for (int i = 0; i < text.Length; i += chunkSize)
        {
            var chunk = text.Substring(i, Math.Min(chunkSize, text.Length - i));
            chunks.Add(chunk);
        }
        return chunks;
    }
}

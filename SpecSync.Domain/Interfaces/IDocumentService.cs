using SpecSync.Domain.Entities;

namespace SpecSync.Domain.Interfaces;

public interface IDocumentService
{
    Task<Guid> UploadDocumentAsync(Stream fileStream, string fileName);
    Task<List<DocumentChunk>> SearchSimilarChunksAsync(string query, int topK = 3);
}

using SpecSync.Domain.Entities;

namespace SpecSync.Domain.Interfaces;

public interface IChatService
{
    Task<string> GetAnswerAsync(string question, List<DocumentChunk> contextChunks);
    IAsyncEnumerable<string> StreamAnswerAsync(
        string question, 
        List<DocumentChunk> contextChunks,
        List<(string role, string content)>? conversationHistory = null);
}

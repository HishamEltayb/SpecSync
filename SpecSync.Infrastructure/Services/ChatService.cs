using SpecSync.Domain.Entities;
using SpecSync.Domain.Interfaces;
using LangChain.Providers.OpenAI;

namespace SpecSync.Infrastructure.Services;

public class ChatService : IChatService
{
    private readonly OpenAiChatModel _chatModel;

    public ChatService(OpenAiChatModel chatModel)
    {
        _chatModel = chatModel;
    }

    public async Task<string> GetAnswerAsync(string question, List<DocumentChunk> contextChunks)
    {
        var context = string.Join("\n\n", contextChunks.Select(c => c.Content));
        var prompt = $@"Based on the following context, answer the question. If the answer is not in the context, say so.

Context:
{context}

Question: {question}

Answer:";

        var fullResponse = new System.Text.StringBuilder();
        await foreach (var response in _chatModel.GenerateAsync(prompt))
        {
            fullResponse.Append(response.LastMessageContent ?? string.Empty);
        }
        return fullResponse.ToString();
    }

    public async IAsyncEnumerable<string> StreamAnswerAsync(
        string question, 
        List<DocumentChunk> contextChunks,
        List<(string role, string content)>? conversationHistory = null)
    {
        var context = string.Join("\n\n", contextChunks.Select(c => c.Content));
        
        // Build conversation history string
        var historyText = "";
        if (conversationHistory != null && conversationHistory.Any())
        {
            historyText = "Previous conversation:\n" + 
                string.Join("\n", conversationHistory.Select(h => $"{h.role}: {h.content}")) + 
                "\n\n";
        }
        
        var prompt = $@"{historyText}Based on the following context from the document, answer the question. 

Context:
{context}

Question: {question}

Instructions: If this is a follow-up question (like 'how many', 'tell me more', 'what about'), use the previous conversation to understand what the user is asking about. If the answer is not in the context, say so.

Answer:";

        await foreach (var response in _chatModel.GenerateAsync(prompt))
        {
            yield return response.LastMessageContent ?? string.Empty;
        }
    }
}

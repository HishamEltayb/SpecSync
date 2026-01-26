using SpecSync.Domain.Entities;
using SpecSync.Domain.Interfaces;
using LangChain.Providers.OpenAI;
using LangChain.Providers;

namespace SpecSync.Infrastructure.Services;

public class ChatService : IChatService
{
    private readonly OpenAiChatModel _chatModel;
    private readonly OpenAI.Chat.ChatClient _chatClient;

    public ChatService(OpenAiChatModel chatModel, OpenAI.Chat.ChatClient chatClient)
    {
        _chatModel = chatModel;
        _chatClient = chatClient;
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
        // Keep LangChain for the non-streaming method as it works fine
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
        
        var messages = new List<OpenAI.Chat.ChatMessage>();
        
        // System prompt with context
        messages.Add(new OpenAI.Chat.SystemChatMessage($@"You are a helpful assistant. Use the following context to answer the user's question. If the answer is not in the context, say so.

Context:
{context}"));

        // Conversation history
        if (conversationHistory != null)
        {
            foreach (var (role, content) in conversationHistory)
            {
                if (role == "user")
                    messages.Add(new OpenAI.Chat.UserChatMessage(content));
                else if (role == "assistant")
                    messages.Add(new OpenAI.Chat.AssistantChatMessage(content));
            }
        }

        // Current question
        messages.Add(new OpenAI.Chat.UserChatMessage(question));

        // Instructions for the query
        messages.Add(new OpenAI.Chat.UserChatMessage("Instructions: If this is a follow-up question (like 'how many', 'tell me more', 'what about'), use the previous conversation to understand what the user is asking about."));

        // Stream the response
        await foreach (var update in _chatClient.CompleteChatStreamingAsync(messages))
        {
            foreach (var contentPart in update.ContentUpdate)
            {
                if (!string.IsNullOrEmpty(contentPart.Text))
                {
                    yield return contentPart.Text;
                }
            }
        }
    }
}

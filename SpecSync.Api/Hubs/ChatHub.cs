using Microsoft.AspNetCore.SignalR;
using SpecSync.Domain.Interfaces;

namespace SpecSync.Api.Hubs;

public class ChatHub : Hub
{
    private readonly IDocumentService _documentService;
    private readonly IChatService _chatService;
    
    // Store conversation history per connection
    private static readonly Dictionary<string, List<(string role, string content)>> ConversationHistory = new();
    private const int MaxHistoryMessages = 10; // Keep last 5 exchanges (10 messages)

    public ChatHub(IDocumentService documentService, IChatService chatService)
    {
        _documentService = documentService;
        _chatService = chatService;
    }

    public async Task AskQuestion(string question)
    {
        var connectionId = Context.ConnectionId;
        
        // Initialize conversation history for this connection if not exists
        if (!ConversationHistory.ContainsKey(connectionId))
        {
            ConversationHistory[connectionId] = new List<(string, string)>();
        }

        // Adaptive chunk retrieval based on query type
        var topK = 10; // Default: get more chunks for better coverage
        
        // If asking about lists, counts, or comprehensive info, get even more chunks
        if (question.Contains("list", StringComparison.OrdinalIgnoreCase) ||
            question.Contains("all", StringComparison.OrdinalIgnoreCase) ||
            question.Contains("how many", StringComparison.OrdinalIgnoreCase) ||
            question.Contains("references", StringComparison.OrdinalIgnoreCase) ||
            question.Contains("count", StringComparison.OrdinalIgnoreCase))
        {
            topK = 20; // Retrieve more chunks for comprehensive queries
        }

        // Search for similar chunks
        var contextChunks = await _documentService.SearchSimilarChunksAsync(question, topK);

        // Check if any documents exist
        if (contextChunks.Count == 0)
        {
            await Clients.Caller.SendAsync("ReceiveToken", "No documents found. Please upload a PDF document first to ask questions about it.");
            await Clients.Caller.SendAsync("ReceiveComplete");
            return;
        }

        // Add user question to history
        ConversationHistory[connectionId].Add(("user", question));
        
        // Keep only last N messages
        if (ConversationHistory[connectionId].Count > MaxHistoryMessages)
        {
            ConversationHistory[connectionId] = ConversationHistory[connectionId]
                .Skip(ConversationHistory[connectionId].Count - MaxHistoryMessages)
                .ToList();
        }

        // Stream the answer with conversation history
        var responseTokens = new List<string>();
        await foreach (var token in _chatService.StreamAnswerAsync(question, contextChunks, ConversationHistory[connectionId]))
        {
            responseTokens.Add(token);
            await Clients.Caller.SendAsync("ReceiveToken", token);
        }

        // Add assistant response to history
        var fullResponse = string.Join("", responseTokens);
        ConversationHistory[connectionId].Add(("assistant", fullResponse));

        await Clients.Caller.SendAsync("ReceiveComplete");
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        // Clean up conversation history when user disconnects
        ConversationHistory.Remove(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}

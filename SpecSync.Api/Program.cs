using Microsoft.EntityFrameworkCore;
using SpecSync.Domain.Interfaces;
using SpecSync.Infrastructure.Data;
using SpecSync.Infrastructure.Services;
using LangChain.Providers.OpenAI;
using Npgsql;
using SpecSync.Api.Hubs;
using OpenAI.Chat;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SignalR
builder.Services.AddSignalR();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Host=localhost;Port=5433;Database=specsync;Username=admin;Password=password";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Ensure pgvector extension is created
using (var connection = new NpgsqlConnection(connectionString))
{
    connection.Open();
    using var command = new NpgsqlCommand("CREATE EXTENSION IF NOT EXISTS vector;", connection);
    command.ExecuteNonQuery();
}

// LangChain OpenAI
var openAiApiKey = builder.Configuration["OpenAI:ApiKey"] 
    ?? throw new InvalidOperationException("OpenAI:ApiKey is not configured");

var openAiProvider = new OpenAiProvider(openAiApiKey);
var embeddingModel = new OpenAiEmbeddingModel(openAiProvider, "text-embedding-3-small");
var chatModel = new OpenAiChatModel(openAiProvider, "gpt-4o-mini");

builder.Services.AddSingleton(embeddingModel);
builder.Services.AddSingleton(chatModel);

// Official OpenAI Client for Streaming
builder.Services.AddSingleton(sp => new ChatClient("gpt-4o-mini", openAiApiKey));

// Application services
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IChatService, ChatService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowReactApp");

app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/chathub");

// Ensure database is created and schema is set up
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    // Create tables first
    dbContext.Database.EnsureCreated();
    
    // Convert Embedding column to vector type if it exists as text
    var connection = dbContext.Database.GetDbConnection();
    if (connection.State != System.Data.ConnectionState.Open)
    {
        await connection.OpenAsync();
    }
    
    using var command = connection.CreateCommand();
    command.CommandText = @"
        DO $$ 
        BEGIN
            IF EXISTS (
                SELECT 1 FROM information_schema.columns 
                WHERE table_name = 'DocumentChunks' 
                AND column_name = 'Embedding'
            ) THEN
                BEGIN
                    ALTER TABLE ""DocumentChunks"" 
                    ALTER COLUMN ""Embedding"" TYPE vector USING ""Embedding""::
text::vector;
                EXCEPTION WHEN OTHERS THEN
                    -- Column might already be vector type, ignore
                    NULL;
                END;
            END IF;
        END $$;";
    
    try
    {
        await command.ExecuteNonQueryAsync();
    }
    catch
    {
        // Ignore errors - column might already be correct type
    }
}

app.Urls.Add("http://localhost:5001");
app.Run();

# SpecSync - Local RAG Application

A simple, efficient MVP for a Retrieval-Augmented Generation (RAG) application that runs locally.

## Technology Stack

- **Backend**: ASP.NET Core 8 Web API
- **AI Logic**: LangChain.NET
- **Database**: PostgreSQL with pgvector extension (Docker)
- **ORM**: Entity Framework Core
- **Real-Time**: SignalR
- **Frontend**: React (Vite) + TypeScript

## Prerequisites

- .NET 8 SDK
- Node.js and npm
- Docker and Docker Compose
- OpenAI API Key

## Setup Instructions

### 1. Start PostgreSQL Database

```bash
docker-compose up -d
```

This will start PostgreSQL with pgvector extension on port 5432.

### 2. Configure OpenAI API Key

Edit `SpecSync.Api/appsettings.json` and set your OpenAI API key:

```json
{
  "OpenAI": {
    "ApiKey": "your-openai-api-key-here"
  }
}
```

### 3. Build and Run Backend

```bash
cd SpecSync.Api
dotnet restore
dotnet run
```

The API will run on `http://localhost:5000`

### 4. Build and Run Frontend

```bash
cd frontend
npm install
npm run dev
```

The frontend will run on `http://localhost:5173`

## Usage

1. **Upload a PDF**: Use the file upload button to upload a PDF document. The system will:
   - Extract text from the PDF
   - Split it into chunks (1000 characters each)
   - Generate embeddings using OpenAI
   - Store everything in PostgreSQL

2. **Ask Questions**: Type a question in the chat interface and click "Ask". The system will:
   - Convert your question to a vector
   - Search for the top 3 most similar chunks
   - Use OpenAI to generate an answer based on the context
   - Stream the response token-by-token in real-time

## Project Structure

```
SpecSync/
├── SpecSync.Domain/          # Entities and Interfaces
├── SpecSync.Infrastructure/   # EF Core, OpenAI, PDF parsing
├── SpecSync.Api/             # Controllers and SignalR Hub
├── frontend/                 # React application
└── docker-compose.yml        # PostgreSQL configuration
```

## Database Schema

- **Documents**: Stores uploaded document metadata
- **DocumentChunks**: Stores text chunks with vector embeddings (pgvector)

## API Endpoints

- `POST /api/documents/upload` - Upload a PDF document
- SignalR Hub: `/chathub` - Real-time chat for questions



RAG is a technique where we fetch relevant data from our own database and feed it to the AI as context, so it answers accurately without hallucinations.

To do this efficiently, we use Vector Search. We convert both our PDF text and the user's question into embeddings (mathematical vectors). This allows us to search by semantic meaning rather than just keywords. For example, a user can search for 'salary' and find results about 'compensation' because they are mathematically close in vector space.

<=>: This represents the "Cosine Distance" operator in PostgreSQL. It calculates the mathematical distance between the Question Vector and the Document Chunk Vector.
# SpecSync

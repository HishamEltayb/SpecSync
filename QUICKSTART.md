# Quick Start Guide

## Prerequisites Check
- [ ] .NET 8 SDK installed (`dotnet --version`)
- [ ] Node.js installed (`node --version`)
- [ ] Docker installed (`docker --version`)
- [ ] OpenAI API key

## Step-by-Step Setup

### 1. Start PostgreSQL with pgvector
```bash
docker-compose up -d
```

Wait for the database to be ready (about 10-15 seconds).

### 2. Configure OpenAI API Key

Edit `SpecSync.Api/appsettings.json`:
```json
{
  "OpenAI": {
    "ApiKey": "sk-your-actual-api-key-here"
  }
}
```

### 3. Run the Backend

```bash
cd SpecSync.Api
dotnet restore
dotnet run
```

The API will start on `http://localhost:5000`

**Note**: On first run, the database schema will be created automatically.

### 4. Run the Frontend (in a new terminal)

```bash
cd frontend
npm install
npm run dev
```

The frontend will start on `http://localhost:5173`

### 5. Test the Application

1. Open `http://localhost:5173` in your browser
2. Upload a PDF file using the upload button
3. Wait for "Document uploaded successfully" message
4. Type a question about the document content
5. Click "Ask" and watch the answer stream in real-time

## Troubleshooting

### Database Connection Issues
- Ensure Docker is running: `docker ps`
- Check if PostgreSQL container is up: `docker-compose ps`
- Verify connection string in `appsettings.json`

### OpenAI API Errors
- Verify your API key is correct
- Check you have credits in your OpenAI account
- Ensure the API key has proper permissions

### SignalR Connection Issues
- Ensure backend is running on port 5000
- Check browser console for connection errors
- Verify CORS settings in `Program.cs`

### Vector Search Not Working
- Ensure pgvector extension is installed: The app will create it automatically
- Check database logs: `docker-compose logs postgres`

## Project Structure

```
SpecSync/
├── SpecSync.Domain/          # Domain entities and interfaces
│   ├── Entities/
│   └── Interfaces/
├── SpecSync.Infrastructure/  # Data access and services
│   ├── Data/                 # EF Core DbContext
│   └── Services/             # Document and Chat services
├── SpecSync.Api/             # Web API and SignalR
│   ├── Controllers/          # REST endpoints
│   └── Hubs/                 # SignalR hubs
├── frontend/                 # React application
└── docker-compose.yml        # PostgreSQL setup
```

## API Endpoints

- `POST /api/documents/upload` - Upload a PDF document
- SignalR Hub: `/chathub` - Real-time chat endpoint

## Next Steps

- The application is ready to use!
- Upload PDFs and ask questions
- All data is stored locally in PostgreSQL

# SpecSync - Makefile for Service Orchestration
# Developer: Hisham Eltayb
# Description: Simplified service management for the SpecSync RAG application

.PHONY: help db backend frontend all stop clean logs

# Default target
help:
	@echo "SpecSync - Service Management Makefile"
	@echo ""
	@echo "Available targets:"
	@echo "  make all       - Start all services (database, backend, frontend)"
	@echo "  make db        - Start PostgreSQL database with pgvector"
	@echo "  make backend   - Start .NET backend API with hot reload"
	@echo "  make frontend  - Start React frontend with Vite dev server"
	@echo "  make stop      - Stop all running services"
	@echo "  make clean     - Stop services and remove containers/volumes"
	@echo "  make logs      - Show logs from all services"
	@echo "  make test      - Run backend tests"
	@echo "  make build     - Build backend for production"
	@echo " ASPNETCORE_ENVIRONMENT=Production dotnet run --configuration Release "
	@echo ""
	@echo "Quick Start:"
	@echo "  1. make all    - Starts everything"
	@echo "  2. Open http://localhost:5173"
	@echo "  3. Upload a PDF and ask questions!"
	@echo ""

# Start database only
db:
	@echo "🐘 Starting PostgreSQL with pgvector..."
	@docker-compose up -d
	@echo "✅ Database running on port 5433"
	@echo "   Connection: postgresql://admin:password@localhost:5433/specsync"

# Start backend API
backend:
	@echo "🔧 Starting .NET backend API..."
	@echo "⚡ Hot reload enabled - edit code and see changes instantly!"
	@cd SpecSync.Api && dotnet watch run

# Start frontend dev server
frontend:
	@echo "⚛️  Starting React frontend with Vite..."
	@cd frontend && npm run dev

# Start all services (parallel execution in separate terminals required)
all:
	@echo "🚀 Starting SpecSync - Full Stack RAG Application"
	@echo ""
	@echo "Starting services in order:"
	@echo "1. PostgreSQL database..."
	@docker-compose up -d
	@sleep 3
	@echo "✅ Database ready on port 5433"
	@echo ""
	@echo "2. Backend API..."
	@echo "   Run in new terminal: make backend"
	@echo ""
	@echo "3. Frontend..."
	@echo "   Run in new terminal: make frontend"
	@echo ""
	@echo "Or use: make run-all-tmux (if tmux is installed)"

# Stop all services
stop:
	@echo "🛑 Stopping all services..."
	@docker-compose down
	@pkill -f "dotnet watch" || true
	@pkill -f "vite" || true
	@echo "✅ All services stopped"

# Clean everything (removes containers and volumes)
clean: stop
	@echo "🧹 Cleaning Docker containers and volumes..."
	@docker-compose down -v
	@echo "✅ Clean complete - database data removed"

# Show logs from all services
logs:
	@echo "📋 Docker logs (PostgreSQL):"
	@docker-compose logs -f

# Build backend for production
build:
	@echo "🏗️  Building backend for production..."
	@cd SpecSync.Api && dotnet publish -c Release -o ./publish
	@echo "✅ Build complete: SpecSync.Api/publish/"

# Install frontend dependencies
install-frontend:
	@echo "📦 Installing frontend dependencies..."
	@cd frontend && npm install
	@echo "✅ Frontend dependencies installed"

# Check if required tools are installed
check:
	@echo "🔍 Checking required tools..."
	@command -v docker >/dev/null 2>&1 || { echo "❌ Docker not found. Please install Docker."; exit 1; }
	@command -v docker-compose >/dev/null 2>&1 || { echo "❌ Docker Compose not found."; exit 1; }
	@command -v dotnet >/dev/null 2>&1 || { echo "❌ .NET SDK not found. Please install .NET 10.0"; exit 1; }
	@command -v node >/dev/null 2>&1 || { echo "❌ Node.js not found. Please install Node.js 18+"; exit 1; }
	@echo "✅ All required tools are installed!"
	@echo "   Docker: $(shell docker --version)"
	@echo "   .NET: $(shell dotnet --version)"
	@echo "   Node: $(shell node --version)"

# Development workflow helpers
dev-backend:
	@echo "🔧 Starting backend in development mode..."
	@cd SpecSync.Api && dotnet watch run --launch-profile Development

dev-frontend:
	@echo "⚛️  Starting frontend in development mode..."
	@cd frontend && npm run dev

# Database management
db-reset:
	@echo "⚠️  Resetting database (all data will be lost)..."
	@docker-compose down -v
	@docker-compose up -d
	@sleep 5
	@echo "✅ Database reset complete"


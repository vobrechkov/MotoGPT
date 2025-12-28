# AGENTS.md

## Project Overview

MotoGPT is a vehicle search/reservation app demonstrating ChatGPT integration via MCP (Model Context Protocol). Users search motorcycles and book test drives through a ChatGPT widget.

## Tech Stack

- **.NET 10** with Aspire 13 orchestration
- **PostgreSQL** with EF Core ORM
- **React 19** with OpenAI Apps SDK for ChatGPT widget
- **MCP Server** using ModelContextProtocol library

## Architecture

```
src/
├── MotoGPT.AppHost/           # Aspire orchestrator (entry point)
├── MotoGPT.ServiceDefaults/   # Shared Aspire configuration
├── MotoGPT.Vehicles.Api/      # REST API (DDD feature folders)
│   └── Features/{Vehicles,Reservations}/
├── MotoGPT.Vehicles.Mcp/      # MCP server for ChatGPT
│   └── Tools/VehicleTools.cs  # MCP tool definitions
├── MotoGPT.UI.OpenAI/         # React widget (builds to assets/)
└── MotoGPT.Tests/             # Integration tests
```

## Key Patterns

- **Feature folders**: API organized by domain (`Features/Vehicles/`, `Features/Reservations/`)
- **Minimal APIs**: Endpoints in `Endpoints/` folders with extension methods
- **FluentValidation**: Request validation in `Validators/` folders
- **MCP Tools**: Defined as static methods with `[McpServerTool]` attribute

## Development Commands

```bash
# Build widget (required before running)
cd src/MotoGPT.UI.OpenAI && npm install && npm run build

# Run full stack (starts Postgres, API, MCP server)
dotnet run --project src/MotoGPT.AppHost

# Run tests
dotnet test
```

## Code Guidelines

1. **C# conventions**: Use `nullable`, `ImplicitUsings`, minimal APIs
2. **New features**: Add to appropriate `Features/` folder with endpoint, model, validator
3. **MCP tools**: Add to `Tools/VehicleTools.cs` with proper `[Description]` attributes
4. **Widget changes**: Edit `src/MotoGPT.UI.OpenAI/src/`, then `npm run build`
5. **Database changes**: Add EF migration via `dotnet ef migrations add <Name>`

## Testing with ChatGPT

1. Run app via Aspire
2. Expose MCP port with `ngrok http <port>` or `cloudflared`
3. Add MCP server URL in ChatGPT Settings → Beta Features

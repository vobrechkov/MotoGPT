# MotoGPT Sample Car Search / OpenAI Apps SDK App

MotoGPT is a sample application demonstrating how to create a ChatGPT app UI and connect it with an existing application.

# Technology Stack

- .NET Aspire 13 for project orchestration 
- .NET 10 APIs following DDD using micro-services architecture 
- React for OpenAI App UI 
- PostgreSQL for relational database store
- Entity Framework Core for ORM

# Architecture

The MotoGPT application consists of three main components:

1. **MotoGPT.Vehicles.Api** - REST API for vehicle search and reservations
2. **MotoGPT.Vehicles.Mcp** - MCP server that exposes the API to ChatGPT
3. **MotoGPT.UI.OpenAI** - React widget that renders in ChatGPT

## Data Flow

```
ChatGPT Platform
    ↓ (connects to MCP server)
MotoGPT.Vehicles.Mcp (MCP Server)
    ├─→ Serves widget HTML as MCP resource
    └─→ Exposes MCP tools (search-vehicles, get-vehicle-details, create-reservation)
        ↓
MotoGPT.Vehicles.Api (REST API)
    ↓
PostgreSQL Database
```

### Vehicle Search API

An API that exposes standard endpoints for searching vehicles. 

### Vehicle Reservation API

An API that allows customers to reserve a test drive for a chosen vehicle. 

### Examples Vehicle APIs:

- https://docs.carapis.com/parsers/cargurus.com/api-reference
- https://carapi.app/docs

## OpenAI App UI

The ChatGPT front-end for interacting with the Vehicle Search and Vehicle Purchase API. The goal is to showcase an example ChatGPT app that allows users to find vehicles and, optionally, schedule a test drive. 

### OpenAI Apps SDK Examples:
- https://github.com/openai/openai-apps-sdk-examples/tree/main/kitchen_sink_server_node
- https://github.com/openai/openai-apps-sdk-examples/blob/main/pizzaz_server_node

### OpenAI Apps SDK Documentation:
- https://developers.openai.com/apps-sdk

# Goal

Create a fully functioning example solution (MVP) that satisfied the above requirements.

# Getting Started

## Prerequisites

- .NET 10 SDK
- Node.js 18+ and npm
- PostgreSQL (managed by Aspire)
- ngrok or cloudflared (for local ChatGPT testing)

## Local Development

### 1. Build the Widget

```bash
cd src/MotoGPT.UI.OpenAI
npm install
npm run build
```

This creates `assets/vehicle-widget.html` which is served by the MCP server.

### 2. Run the Application

```bash
# From the solution root
dotnet run --project src/MotoGPT.AppHost
```

This starts:
- PostgreSQL database with PgAdmin
- MotoGPT.Vehicles.Api (REST API)
- MotoGPT.Vehicles.Mcp (MCP server)

Check the Aspire dashboard for service endpoints and health status.

### 3. Test with ChatGPT

To test the full integration with ChatGPT:

1. **Find the MCP server port** from the Aspire dashboard
2. **Expose it publicly** using ngrok or cloudflared:
   ```bash
   ngrok http <mcp-port>
   # or
   cloudflared tunnel --url http://localhost:<mcp-port>
   ```
3. **Connect ChatGPT** to your MCP server:
   - Open ChatGPT Settings
   - Go to Beta Features → Add MCP Server
   - Enter your public URL
4. **Test the integration**:
   - Ask ChatGPT to search for vehicles
   - The widget should appear with interactive UI
   - Try making a reservation

## Project Structure

```
src/
├── MotoGPT.AppHost/              # .NET Aspire orchestrator
├── MotoGPT.ServiceDefaults/      # Shared Aspire configuration
├── MotoGPT.Vehicles.Api/         # REST API service
├── MotoGPT.Vehicles.Mcp/         # MCP server for ChatGPT integration
│   ├── Tools/                    # MCP tool implementations
│   ├── McpSessionManager.cs      # Session management
│   ├── McpEndpoints.cs           # HTTP/SSE endpoints
│   └── WidgetResourceProvider.cs # Widget serving
└── MotoGPT.UI.OpenAI/           # React widget
    ├── src/                      # Widget source code
    ├── scripts/build.mjs         # Build script
    └── assets/                   # Built widget output
```

## Additional Documentation

- [MotoGPT.UI.OpenAI README](src/MotoGPT.UI.OpenAI/README.md) - Widget development guide
- [Plan Document](.claude/plans/valiant-chasing-cocke.md) - Architecture decisions and refactoring plan 
# MotoGPT OpenAI Apps UI

This project contains the React-based widget for the MotoGPT vehicle rental application, built using the OpenAI Apps SDK UI.

## Architecture

The widget is designed to run inside ChatGPT's iframe environment and communicates with ChatGPT through the `window.openai` global object provided by the OpenAI Apps SDK.

### Components

- **React Widget** ([src/index.tsx](src/index.tsx)) - Interactive vehicle search and reservation UI
- **Build Script** ([scripts/build.mjs](scripts/build.mjs)) - Bundles the React app into a self-contained HTML file
- **Widget HTML** (assets/vehicle-widget.html) - Generated build output served as MCP resource

### How It Works

1. The widget is built into a single HTML file with inlined JavaScript
2. The MCP server ([MotoGPT.Vehicles.Mcp](../MotoGPT.Vehicles.Mcp)) serves this HTML as an MCP resource
3. ChatGPT fetches the widget resource and renders it in an iframe
4. The widget receives tool outputs via `window.openai.toolOutput`
5. Users can interact with the widget to search vehicles and make reservations
6. The widget can trigger MCP tool calls via `window.openai.callTool()`

## Development Workflow

### Prerequisites

- Node.js 18.0.0 or higher
- npm

### Build the Widget

```bash
# Install dependencies
npm install

# Build the widget
npm run build
```

This creates `assets/vehicle-widget.html` which is served by the MCP server.

### Testing

Since the widget requires the `window.openai` global object provided by ChatGPT, you cannot test it standalone in a browser. Instead, use one of these approaches:

#### Option 1: ChatGPT with Local Tunnel (Recommended)

1. **Build the widget**
   ```bash
   npm run build
   ```

2. **Start the Aspire AppHost** (from solution root)
   ```bash
   dotnet run --project src/MotoGPT.AppHost
   ```

3. **Expose MCP server publicly** using ngrok or cloudflared
   ```bash
   # Find the port the vehicles-mcp service is running on (check Aspire dashboard)
   # Then expose it:
   ngrok http <mcp-port>
   # or
   cloudflared tunnel --url http://localhost:<mcp-port>
   ```

4. **Connect ChatGPT to your MCP server**
   - Open ChatGPT
   - Go to Settings → Beta Features → Add MCP Server
   - Enter your ngrok/cloudflared URL
   - Test the tools and widget

5. **Iterate quickly**
   - Make changes to the widget code
   - Run `npm run build` to rebuild
   - Restart the MCP server (or wait for hot reload if configured)
   - ChatGPT will fetch the updated widget

#### Option 2: MCP Inspector (Limited Testing)

Use OpenAI's MCP Inspector tool to test MCP tools and resources locally:

```bash
# Install MCP Inspector (if available)
npm install -g @modelcontextprotocol/inspector

# Run against your local MCP server
mcp-inspector http://localhost:<mcp-port>/mcp
```

**Note:** This may not fully support the iframe environment needed for widget testing.

#### Option 3: Direct API Testing

Test the MCP endpoints directly without the widget:

```bash
# Test the SSE connection
curl http://localhost:<mcp-port>/mcp

# Test a tool call (requires session ID from SSE connection)
curl -X POST 'http://localhost:<mcp-port>/mcp/messages?sessionId=<session-id>' \
  -H 'Content-Type: application/json' \
  -d '{
    "jsonrpc": "2.0",
    "method": "tools/call",
    "params": {
      "name": "search-vehicles",
      "arguments": {
        "category": "Sport",
        "location": "San Jose"
      }
    },
    "id": 1
  }'
```

## Project Structure

```
src/
├── index.tsx              # Main React component
├── types.ts              # TypeScript type definitions
├── styles.css            # Widget styles
├── use-openai-global.ts  # Hook for window.openai integration
└── use-widget-state.ts   # Hook for widget state persistence

scripts/
└── build.mjs             # esbuild configuration

assets/
└── vehicle-widget.html   # Built widget (generated, not checked in)
```

## Key Hooks

### `useOpenAiGlobal(key)`

Subscribes to the `window.openai` global object and provides reactive access to OpenAI SDK state.

```typescript
const toolOutput = useOpenAiGlobal('toolOutput');
const api = useOpenAiGlobal('api');
```

### `useWidgetState()`

Manages persistent widget state across tool calls using `window.openai.setWidgetState()`.

```typescript
const [state, setState] = useWidgetState<WidgetState>();
```

## OpenAI Apps SDK UI Components

The widget uses components from `@openai/apps-sdk-ui`:

- `Badge` - Category and status indicators
- `Button` - Action buttons
- `Input` - Text input fields
- `Select` - Dropdown selectors
- `Image` - Vehicle images
- `Flex` - Layout container
- `Heading` - Section headers
- `Text` - Text display

## Important Notes

### Widget Requirements

- The widget **must** be built before the MCP server starts
- The widget relies on `window.openai` which only exists in ChatGPT's iframe
- All styling should be self-contained (no external CSS dependencies)
- The widget should handle missing/undefined data gracefully

### MCP Tool Integration

The widget responds to these MCP tool outputs:

1. **search-vehicles** - Displays vehicle grid with filters
2. **get-vehicle-details** - Shows detailed vehicle information
3. **create-reservation** - Displays reservation confirmation

Tool outputs must include structured content with widget metadata for proper rendering.

### State Persistence

Widget state persists across tool calls using `setWidgetState()`. This allows:
- Remembering selected filters
- Maintaining selected vehicle across navigation
- Preserving form data during reservation flow

## Deployment

For production deployment:

1. Build the widget: `npm run build`
2. Ensure `assets/vehicle-widget.html` is included in the MCP server deployment
3. Set `UI_ASSETS_DIR` environment variable if using a custom path
4. Deploy the MCP server to a publicly accessible URL
5. Submit your app to ChatGPT following OpenAI's submission guidelines

## Resources

- [OpenAI Apps SDK Documentation](https://developers.openai.com/apps-sdk)
- [Apps SDK UI Components](https://github.com/openai/apps-sdk-ui)
- [Model Context Protocol Specification](https://modelcontextprotocol.io/)
- [OpenAI Apps Examples](https://github.com/openai/openai-apps-sdk-examples)

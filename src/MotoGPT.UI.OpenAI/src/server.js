import { createServer } from "node:http";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath, URL } from "node:url";

import { Server } from "@modelcontextprotocol/sdk/server/index.js";
import { SSEServerTransport } from "@modelcontextprotocol/sdk/server/sse.js";
import {
  CallToolRequestSchema,
  ListResourceTemplatesRequestSchema,
  ListResourcesRequestSchema,
  ListToolsRequestSchema,
  ReadResourceRequestSchema,
} from "@modelcontextprotocol/sdk/types.js";
import fetch from "node-fetch";
import { z } from "zod";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const API_BASE_URL = process.env.API_BASE_URL ?? "http://localhost:5000";
const PORT = Number(process.env.PORT ?? 8000);
const assetsDir = path.resolve(__dirname, "..", "assets");
const WIDGET_NAME = "MotoGPT vehicle finder";
const WIDGET_TEMPLATE_URI = "ui://widget/motogpt-vehicle-browser.html";

function loadWidgetHtml() {
  const candidates = [
    path.join(assetsDir, "vehicle-widget.html"),
    ...fs
      .readdirSync(assetsDir)
      .filter((file) => file.startsWith("vehicle-widget-") && file.endsWith(".html"))
      .map((file) => path.join(assetsDir, file)),
  ];

  for (const file of candidates) {
    if (fs.existsSync(file)) {
      return fs.readFileSync(file, "utf8");
    }
  }

  throw new Error(
    `Widget HTML not found. Expected vehicle-widget.html in ${assetsDir}. Run \"npm run build\" first.`
  );
}

const widgetHtml = loadWidgetHtml();

const searchInputSchema = z.object({
  category: z.string().optional(),
  minDailyRate: z.coerce.number().optional(),
  maxDailyRate: z.coerce.number().optional(),
  make: z.string().optional(),
  location: z.string().optional(),
});

const reservationInputSchema = z.object({
  vehicleId: z.coerce.number(),
  customerName: z.string().min(1),
  customerEmail: z.string().email(),
  customerPhone: z.string().min(3),
  startDate: z.string().min(4),
  endDate: z.string().min(4),
});

function widgetDescriptorMeta(invoking = "Loading MotoGPT UI", invoked = "MotoGPT UI ready") {
  return {
    "openai/outputTemplate": WIDGET_TEMPLATE_URI,
    "openai/toolInvocation/invoking": invoking,
    "openai/toolInvocation/invoked": invoked,
    "openai/widgetAccessible": true,
  };
}

function listResources() {
  const meta = widgetDescriptorMeta();
  return [
    {
      uri: WIDGET_TEMPLATE_URI,
      name: WIDGET_NAME,
      description: "MotoGPT vehicle finder UI widget",
      mimeType: "text/html+skybridge",
      _meta: meta,
    },
  ];
}

function toVehicle(dto) {
  return {
    id: dto.id,
    year: dto.year,
    make: dto.make,
    model: dto.model,
    category: dto.category,
    engineSize: dto.engineSize,
    dailyRate: dto.dailyRate,
    color: dto.color,
    location: dto.location,
    imageUrl: dto.imageUrl,
    description: dto.description,
    isAvailable: dto.isAvailable,
  };
}

async function fetchJson(url, options) {
  const response = await fetch(url, {
    headers: { Accept: "application/json" },
    ...options,
  });

  const text = await response.text();
  let data = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch (error) {
      console.warn("Failed to parse JSON", error);
    }
  }

  return { ok: response.ok, status: response.status, statusText: response.statusText, data };
}

async function handleSearchVehicles(args) {
  const parsed = searchInputSchema.parse(args ?? {});
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(parsed)) {
    if (value !== undefined && value !== null && `${value}`.length > 0) {
      params.append(key, String(value));
    }
  }

  const { ok, statusText, data } = await fetchJson(
    `${API_BASE_URL}/api/vehicles?${params.toString()}`
  );

  if (!ok) {
    return {
      content: [
        {
          type: "text",
          text: `Vehicle search failed: ${statusText}`,
        },
      ],
      isError: true,
      _meta: widgetDescriptorMeta(),
    };
  }

  const vehicles = Array.isArray(data?.items) ? data.items.map(toVehicle) : [];
  const summary = `Found ${data?.totalCount ?? vehicles.length} vehicles. Showing page ${data?.page ?? 1}.`;

  return {
    content: [
      {
        type: "text",
        text: summary,
      },
    ],
    structuredContent: {
      vehicles,
      totalCount: data?.totalCount ?? vehicles.length,
      page: data?.page ?? 1,
      totalPages: data?.totalPages ?? 1,
      query: parsed,
      message: summary,
    },
    _meta: widgetDescriptorMeta("Searching vehicles", "Vehicle results"),
  };
}

async function handleCreateReservation(args) {
  const parsed = reservationInputSchema.parse(args ?? {});

  const { ok, statusText, data } = await fetchJson(`${API_BASE_URL}/api/reservations`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      vehicleId: parsed.vehicleId,
      customerName: parsed.customerName,
      customerEmail: parsed.customerEmail,
      customerPhone: parsed.customerPhone,
      startDate: parsed.startDate,
      endDate: parsed.endDate,
    }),
  });

  if (!ok) {
    const message = data?.errors
      ? Object.entries(data.errors)
          .map(([k, v]) => `${k}: ${v}`)
          .join("\n")
      : data?.title || statusText || "Unable to create reservation";

    return {
      content: [
        { type: "text", text: `Reservation failed: ${message}` },
      ],
      isError: true,
      _meta: widgetDescriptorMeta("Submitting reservation", "Reservation failed"),
    };
  }

  const reservation = {
    id: data.id,
    vehicleName: data.vehicleName,
    customerName: data.customerName,
    customerEmail: data.customerEmail,
    customerPhone: data.customerPhone,
    startDate: data.startDate,
    endDate: data.endDate,
    totalCost: data.totalCost,
    status: data.status,
  };

  return {
    content: [
      {
        type: "text",
        text: `Reservation #${reservation.id} confirmed for ${reservation.vehicleName}`,
      },
    ],
    structuredContent: {
      reservation,
      message: `Reservation confirmed for ${reservation.vehicleName}`,
    },
    _meta: widgetDescriptorMeta("Submitting reservation", "Reservation confirmed"),
  };
}

function createMcpServer() {
  const server = new Server(
    {
      name: "motogpt-ui",
      version: "1.0.0",
    },
    {
      capabilities: {
        resources: {},
        tools: {},
      },
    }
  );

  server.setRequestHandler(ListResourcesRequestSchema, async () => ({
    resources: listResources(),
  }));

  server.setRequestHandler(ListResourceTemplatesRequestSchema, async () => ({
    resourceTemplates: listResources().map((resource) => ({
      uriTemplate: resource.uri,
      name: resource.name,
      description: resource.description,
      mimeType: resource.mimeType,
      _meta: resource._meta,
    })),
  }));

  server.setRequestHandler(ReadResourceRequestSchema, async (request) => {
    if (request.params.uri !== WIDGET_TEMPLATE_URI) {
      throw new Error(`Unknown resource: ${request.params.uri}`);
    }

    const meta = widgetDescriptorMeta();
    return {
      contents: [
        {
          uri: WIDGET_TEMPLATE_URI,
          mimeType: "text/html+skybridge",
          text: widgetHtml,
          _meta: meta,
        },
      ],
    };
  });

  server.setRequestHandler(ListToolsRequestSchema, async () => ({
    tools: [
      {
        name: "search-vehicles",
        title: "Search vehicles",
        description: "Search available vehicles for test drives",
        inputSchema: searchInputSchema.toJSON(),
        _meta: widgetDescriptorMeta("Searching vehicles", "Vehicle results"),
        annotations: { readOnlyHint: true, destructiveHint: false, openWorldHint: false },
      },
      {
        name: "create-reservation",
        title: "Create reservation",
        description: "Reserve a vehicle for a date range",
        inputSchema: reservationInputSchema.toJSON(),
        _meta: widgetDescriptorMeta("Submitting reservation", "Reservation confirmed"),
        annotations: { readOnlyHint: false, destructiveHint: false, openWorldHint: false },
      },
    ],
  }));

  server.setRequestHandler(CallToolRequestSchema, async (request) => {
    switch (request.params.name) {
      case "search-vehicles":
        return await handleSearchVehicles(request.params.arguments);
      case "create-reservation":
        return await handleCreateReservation(request.params.arguments);
      default:
        throw new Error(`Unknown tool: ${request.params.name}`);
    }
  });

  return server;
}

function startHttpServer() {
  const sessions = new Map();
  const ssePath = "/mcp";
  const postPath = "/mcp/messages";

  const httpServer = createServer(async (req, res) => {
    if (!req.url) {
      res.writeHead(400).end("Missing URL");
      return;
    }

    const url = new URL(req.url, `http://${req.headers.host ?? "localhost"}`);

    if (
      req.method === "OPTIONS" &&
      (url.pathname === ssePath || url.pathname === postPath)
    ) {
      res.writeHead(204, {
        "Access-Control-Allow-Origin": "*",
        "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
        "Access-Control-Allow-Headers": "content-type",
      });
      res.end();
      return;
    }

    if (req.method === "GET" && url.pathname === ssePath) {
      res.setHeader("Access-Control-Allow-Origin", "*");
      const server = createMcpServer();
      const transport = new SSEServerTransport(postPath, res);
      const sessionId = transport.sessionId;
      sessions.set(sessionId, { server, transport });

      transport.onclose = async () => {
        sessions.delete(sessionId);
        await server.close();
      };

      transport.onerror = (error) => {
        console.error("SSE transport error", error);
      };

      try {
        await server.connect(transport);
      } catch (error) {
        sessions.delete(sessionId);
        console.error("Failed to start SSE session", error);
        if (!res.headersSent) {
          res.writeHead(500).end("Failed to establish SSE connection");
        }
      }
      return;
    }

    if (req.method === "POST" && url.pathname === postPath) {
      res.setHeader("Access-Control-Allow-Origin", "*");
      res.setHeader("Access-Control-Allow-Headers", "content-type");

      const sessionId = url.searchParams.get("sessionId");
      if (!sessionId) {
        res.writeHead(400).end("Missing sessionId query parameter");
        return;
      }

      const session = sessions.get(sessionId);
      if (!session) {
        res.writeHead(404).end("Unknown session");
        return;
      }

      try {
        await session.transport.handlePostMessage(req, res);
      } catch (error) {
        console.error("Failed to process message", error);
        if (!res.headersSent) {
          res.writeHead(500).end("Failed to process message");
        }
      }
      return;
    }

    res.writeHead(404).end("Not Found");
  });

  httpServer.on("clientError", (err, socket) => {
    console.error("HTTP client error", err);
    socket.end("HTTP/1.1 400 Bad Request\r\n\r\n");
  });

  httpServer.listen(PORT, () => {
    console.log(`MotoGPT Apps SDK MCP server listening on http://localhost:${PORT}`);
    console.log(`  SSE: GET http://localhost:${PORT}${ssePath}`);
    console.log(`  POST messages: POST http://localhost:${PORT}${postPath}?sessionId=...`);
  });
}

startHttpServer();

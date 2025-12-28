import { createServer } from "node:http";
import { URL } from "node:url";

import fetch from "node-fetch";

const VEHICLES_MCP_URL = process.env.VEHICLES_MCP_URL ?? "http://localhost:5015";
const PORT = Number(process.env.PORT ?? 8000);
const ssePath = "/mcp";
const postPath = "/mcp/messages";

function okCorsHeaders() {
  return {
    "Access-Control-Allow-Origin": "*",
    "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
    "Access-Control-Allow-Headers": "content-type",
  };
}

async function readRequestBody(req) {
  const chunks = [];
  for await (const chunk of req) {
    chunks.push(Buffer.from(chunk));
  }
  return Buffer.concat(chunks);
}

function startHttpServer() {
  const httpServer = createServer(async (req, res) => {
    if (!req.url) {
      res.writeHead(400).end("Missing URL");
      return;
    }

    const url = new URL(req.url, `http://${req.headers.host ?? "localhost"}`);

    if (req.method === "OPTIONS" && (url.pathname === ssePath || url.pathname === postPath)) {
      res.writeHead(204, okCorsHeaders());
      res.end();
      return;
    }

    if (req.method === "GET" && url.pathname === ssePath) {
      const upstream = await fetch(new URL(ssePath, VEHICLES_MCP_URL), {
        headers: { Accept: "text/event-stream" },
      });

      res.writeHead(upstream.status, {
        ...okCorsHeaders(),
        "Content-Type": upstream.headers.get("content-type") ?? "text/event-stream",
        "Cache-Control": upstream.headers.get("cache-control") ?? "no-cache",
        "X-MCP-Session-Id": upstream.headers.get("x-mcp-session-id") ?? undefined,
      });

      if (upstream.body) {
        upstream.body.on("error", (err) => {
          console.error("Upstream SSE error", err);
          res.destroy(err);
        });
        upstream.body.pipe(res);
        req.on("close", () => upstream.body?.destroy());
      } else {
        res.end();
      }
      return;
    }

    if (req.method === "POST" && url.pathname === postPath) {
      const sessionId = url.searchParams.get("sessionId");
      if (!sessionId) {
        res.writeHead(400, okCorsHeaders()).end("Missing sessionId query parameter");
        return;
      }

      const body = await readRequestBody(req);
      const upstream = await fetch(
        new URL(`${postPath}?sessionId=${encodeURIComponent(sessionId)}`, VEHICLES_MCP_URL),
        {
          method: "POST",
          headers: {
            "content-type": req.headers["content-type"] ?? "application/json",
            accept: req.headers["accept"] ?? "application/json",
          },
          body,
        }
      );

      const text = await upstream.text();
      res.writeHead(upstream.status, okCorsHeaders());
      res.end(text);
      return;
    }

    if (url.pathname === "/health" || url.pathname === "/alive") {
      res.writeHead(200, { "content-type": "text/plain" }).end("ok");
      return;
    }

    res.writeHead(404).end("Not Found");
  });

  httpServer.on("clientError", (err, socket) => {
    console.error("HTTP client error", err);
    socket.end("HTTP/1.1 400 Bad Request\r\n\r\n");
  });

  httpServer.listen(PORT, () => {
    console.log(`MotoGPT UI proxy listening on http://localhost:${PORT}`);
    console.log(`  Proxying MCP to ${VEHICLES_MCP_URL}${ssePath}`);
  });
}

startHttpServer();

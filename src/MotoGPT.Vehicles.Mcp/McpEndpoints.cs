using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;

namespace MotoGPT.Vehicles.Mcp;

public static class McpEndpoints
{
    public static async Task HandleSseConnection(HttpContext context, McpSessionManager sessions, ILogger<McpSessionManager> logger)
    {
        if (HttpMethods.Options.Equals(context.Request.Method, StringComparison.OrdinalIgnoreCase))
        {
            ApplyCors(context.Response);
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        ApplyCors(context.Response);
        context.Response.Headers.Append("Cache-Control", "no-cache");
        context.Response.Headers.Append("Content-Type", "text/event-stream");

        var session = await sessions.StartSessionAsync(context);

        try
        {
            await session.Completion;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error while running MCP session {SessionId}", session.SessionId);
        }
        finally
        {
            await sessions.EndSessionAsync(session.SessionId);
        }
    }

    public static async Task HandleMessagePost(HttpContext context, McpSessionManager sessions, ILogger<McpSessionManager> logger)
    {
        if (HttpMethods.Options.Equals(context.Request.Method, StringComparison.OrdinalIgnoreCase))
        {
            ApplyCors(context.Response);
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        ApplyCors(context.Response);

        var sessionId = context.Request.Query["sessionId"].ToString();
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("Missing sessionId query parameter", context.RequestAborted);
            return;
        }

        JsonRpcMessage? message;
        try
        {
            message = await JsonSerializer.DeserializeAsync<JsonRpcMessage>(
                context.Request.Body,
                McpJsonUtilities.DefaultOptions,
                context.RequestAborted);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to deserialize MCP message");
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("Invalid JSON payload", context.RequestAborted);
            return;
        }

        if (message is null)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("Empty MCP message", context.RequestAborted);
            return;
        }

        var delivered = await sessions.DeliverMessageAsync(sessionId, message, context.RequestAborted);
        if (!delivered)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsync("Unknown session", context.RequestAborted);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status202Accepted;
    }

    private static void ApplyCors(HttpResponse response)
    {
        response.Headers.AccessControlAllowOrigin = "https://web-sandbox.oaiusercontent.com";
        response.Headers.AccessControlAllowMethods = "GET, POST, OPTIONS";
        response.Headers.AccessControlAllowHeaders = "content-type";
    }
}

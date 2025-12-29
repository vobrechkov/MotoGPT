using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace MotoGPT.Vehicles.Mcp;

public sealed class McpSessionManager(
    IServiceProvider services,
    IOptions<McpServerOptions> options,
    ILoggerFactory loggerFactory)
{
    private readonly McpServerOptions _options = options.Value;
    private readonly ConcurrentDictionary<string, McpSession> _sessions = new();

    public bool TryGetSession(string sessionId, out McpSession session) => _sessions.TryGetValue(sessionId, out session!);

    public async Task<McpSession> StartSessionAsync(HttpContext context)
    {
        var sessionId = Guid.NewGuid().ToString("N");
        var messageEndpoint = $"{context.Request.PathBase}/mcp/messages?sessionId={sessionId}";

        var transport = new SseResponseStreamTransport(context.Response.Body, messageEndpoint, sessionId);
        var scope = services.CreateScope();
        var server = McpServer.Create(transport, _options, loggerFactory, scope.ServiceProvider);

        var session = new McpSession(sessionId, transport, server, scope, loggerFactory.CreateLogger<McpSession>());
        _sessions[sessionId] = session;

        context.Response.Headers.Append("X-MCP-Session-Id", sessionId);
        session.Start(context.RequestAborted);

        return session;
    }

    public async Task<bool> DeliverMessageAsync(string sessionId, JsonRpcMessage message, CancellationToken cancellationToken)
    {
        if (!_sessions.TryGetValue(sessionId, out var session))
        {
            return false;
        }

        await session.OnMessageReceivedAsync(message, cancellationToken);
        return true;
    }

    public async Task EndSessionAsync(string sessionId)
    {
        if (_sessions.TryRemove(sessionId, out var session))
        {
            await session.DisposeAsync();
        }
    }
}

public sealed class McpSession(string sessionId, SseResponseStreamTransport transport, McpServer server, IServiceScope scope, ILogger logger) : IAsyncDisposable
{
    private CancellationTokenSource? _cancellationSource;
    private Task? _runTask;

    public string SessionId { get; } = sessionId;

    public McpServer Server { get; } = server;

    public SseResponseStreamTransport Transport { get; } = transport;

    public Task Completion => _runTask ?? Task.CompletedTask;

    public void Start(CancellationToken requestAborted)
    {
        _cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(requestAborted);
        var token = _cancellationSource.Token;

        _runTask = Task.WhenAny(Server.RunAsync(token), Transport.RunAsync(token));
        _runTask.ContinueWith(_ => logger.LogDebug("MCP session {SessionId} completed", SessionId), TaskScheduler.Default);
    }

    public Task OnMessageReceivedAsync(JsonRpcMessage message, CancellationToken cancellationToken) =>
        Transport.OnMessageReceivedAsync(message, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        try
        {
            _cancellationSource?.Cancel();
        }
        catch
        {
            // Ignore cancellation issues
        }

        if (_runTask is not null)
        {
            await Task.WhenAny(_runTask, Task.Delay(TimeSpan.FromSeconds(2)));
        }

        await Server.DisposeAsync();
        await Transport.DisposeAsync();
        _cancellationSource?.Dispose();
        scope.Dispose();
    }
}

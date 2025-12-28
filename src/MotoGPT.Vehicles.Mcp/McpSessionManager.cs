using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace MotoGPT.Vehicles.Mcp;

public sealed class McpSessionManager
{
    private readonly IServiceProvider _services;
    private readonly McpServerOptions _options;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ConcurrentDictionary<string, McpSession> _sessions = new();

    public McpSessionManager(
        IServiceProvider services,
        IOptions<McpServerOptions> options,
        ILoggerFactory loggerFactory)
    {
        _services = services;
        _options = options.Value;
        _loggerFactory = loggerFactory;
    }

    public bool TryGetSession(string sessionId, out McpSession session) => _sessions.TryGetValue(sessionId, out session!);

    public async Task<McpSession> StartSessionAsync(HttpContext context)
    {
        var sessionId = Guid.NewGuid().ToString("N");
        var messageEndpoint = $"{context.Request.PathBase}/mcp/messages?sessionId={sessionId}";

        var transport = new SseResponseStreamTransport(context.Response.Body, messageEndpoint, sessionId);
        var scope = _services.CreateScope();
        var server = McpServer.Create(transport, _options, _loggerFactory, scope.ServiceProvider);

        var session = new McpSession(sessionId, transport, server, scope, _loggerFactory.CreateLogger<McpSession>());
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

public sealed class McpSession : IAsyncDisposable
{
    private readonly IServiceScope _scope;
    private readonly ILogger _logger;
    private CancellationTokenSource? _cancellationSource;
    private Task? _runTask;

    public McpSession(string sessionId, SseResponseStreamTransport transport, McpServer server, IServiceScope scope, ILogger logger)
    {
        SessionId = sessionId;
        Transport = transport;
        Server = server;
        _scope = scope;
        _logger = logger;
    }

    public string SessionId { get; }

    public McpServer Server { get; }

    public SseResponseStreamTransport Transport { get; }

    public Task Completion => _runTask ?? Task.CompletedTask;

    public void Start(CancellationToken requestAborted)
    {
        _cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(requestAborted);
        var token = _cancellationSource.Token;

        _runTask = Task.WhenAny(Server.RunAsync(token), Transport.RunAsync(token));
        _runTask.ContinueWith(_ => _logger.LogDebug("MCP session {SessionId} completed", SessionId), TaskScheduler.Default);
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
        _scope.Dispose();
    }
}

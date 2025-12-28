using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MotoGPT.Vehicles.Mcp;
using MotoGPT.Vehicles.Mcp.Tools;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddHttpClient<VehiclesApiClient>(client =>
{
    client.BaseAddress = new Uri("https+http://vehicles-api");
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    client.Timeout = TimeSpan.FromSeconds(30);
});

var widgetProvider = WidgetResourceProvider.FromEnvironment(builder.Environment.ContentRootPath);
builder.Services.AddSingleton(widgetProvider);

var mcpBuilder = builder.Services.AddMcpServer(options =>
{
    options.ServerInfo = new Implementation
    {
        Name = "motogpt-vehicles-mcpserver",
        Version = "1.0.0"
    };

    options.Capabilities = new ServerCapabilities
    {
        Tools = new ToolsCapability(),
        Resources = new ResourcesCapability(),
    };

    options.Handlers = new McpServerHandlers
    {
        ListResourcesHandler = (request, _) => ValueTask.FromResult(new ListResourcesResult
        {
            Resources =
            [
                widgetProvider.Descriptor
            ]
        }),
        ListResourceTemplatesHandler = (request, _) => ValueTask.FromResult(new ListResourceTemplatesResult
        {
            ResourceTemplates =
            [
                widgetProvider.Template
            ]
        }),
        ReadResourceHandler = (request, _) =>
        {
            var uri = request?.Params?.Uri ?? string.Empty;
            if (!string.Equals(uri, WidgetResourceProvider.WidgetTemplateUri, StringComparison.Ordinal))
            {
                throw new McpProtocolException($"Unknown resource: {uri}", McpErrorCode.ResourceNotFound);
            }

            return ValueTask.FromResult(new ReadResourceResult
            {
                Contents =
                [
                    widgetProvider.Content
                ]
            });
        }
    };
});

mcpBuilder.WithTools<VehicleTools>(VehicleTools.SerializerOptions);

builder.Services.AddSingleton<McpSessionManager>();

builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("AllowAll");

app.MapGet("/mcp", McpEndpoints.HandleSseConnection);
app.MapPost("/mcp/messages", McpEndpoints.HandleMessagePost);

app.MapDefaultEndpoints();

await app.RunAsync();

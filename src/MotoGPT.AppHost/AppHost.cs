var builder = DistributedApplication.CreateBuilder(args);

// Add PostgreSQL with PgAdmin for database management
var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin()
    .AddDatabase("motogptdb");

// Add API service with PostgreSQL reference
var vehiclesApi = builder.AddProject<Projects.MotoGPT_Vehicles_Api>("vehicles-api")
    .WithHttpHealthCheck("/health")
    .WithReference(postgres).WaitFor(postgres);

var vehiclesMcp = builder.AddProject<Projects.MotoGPT_Vehicles_Mcp>("vehicles-mcp")
    .WithHttpEndpoint(env: "PORT")
    .WithExternalHttpEndpoints()
    .WithReference(vehiclesApi).WaitFor(vehiclesApi);

// Add OpenAI Apps SDK Node.js MCP server
var openaiUI = builder.AddNpmApp("openai-ui", "../MotoGPT.UI.OpenAI")
    .WithHttpEndpoint(env: "PORT")
    .WithExternalHttpEndpoints()
    .WithReference(vehiclesApi).WaitFor(vehiclesApi)
    .WithEnvironment("API_BASE_URL", vehiclesApi.GetEndpoint("http"))
    .WithEnvironment("VEHICLES_MCP_URL", vehiclesMcp.GetEndpoint("http"));

builder.Build().Run();

var builder = DistributedApplication.CreateBuilder(args);

// Add PostgreSQL with PgAdmin for database management
// Use data volume to persist data across container restarts
var postgres = builder.AddPostgres("postgres")
    .WithHostPort(55432)
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgAdmin();

var vehiclesDb = postgres.AddDatabase("vehicles-db");

// Add migration service to apply EF Core migrations before other services start
var migrations = builder.AddProject<Projects.MotoGPT_MigrationService>("migrations")
    .WithReference(vehiclesDb)
    .WaitFor(vehiclesDb);

// Add API service with PostgreSQL reference - waits for migrations to complete
var vehiclesApi = builder.AddProject<Projects.MotoGPT_Vehicles_Api>("vehicles-api")
    .WithHttpHealthCheck("/health")
    .WithReference(vehiclesDb)
    .WaitFor(migrations);

var vehiclesMcp = builder.AddProject<Projects.MotoGPT_Vehicles_Mcp>("vehicles-mcp")
    //.WithHttpEndpoint(name: "mcp", env: "PORT")
    .WithExternalHttpEndpoints()
    .WithReference(vehiclesApi)
    .WaitFor(vehiclesApi);

builder.Build().Run();

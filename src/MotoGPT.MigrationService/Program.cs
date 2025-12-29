using MotoGPT.MigrationService;
using MotoGPT.Vehicles.Api.Infrastructure.Data;

var builder = Host.CreateApplicationBuilder(args);
builder.AddServiceDefaults();
builder.AddNpgsqlDbContext<VehiclesDbContext>("vehicles-db");
builder.Services.AddHostedService<VehiclesDbWorker>();
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(VehiclesDbWorker.ActivitySourceName));
var host = builder.Build();
host.Run();

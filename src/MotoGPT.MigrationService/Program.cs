using MotoGPT.MigrationService;
using MotoGPT.Vehicles.Api.Infrastructure.Data;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddHostedService<Worker>();


builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(Worker.ActivitySourceName));

builder.AddNpgsqlDbContext<VehiclesDbContext>("vehicles-db");

var host = builder.Build();
host.Run();

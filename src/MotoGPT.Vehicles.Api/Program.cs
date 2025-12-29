using FluentValidation;
using MotoGPT.Vehicles.Api.Infrastructure.Data;
using MotoGPT.Vehicles.Api.Infrastructure.Extensions;
using MotoGPT.Vehicles.Api.Features.Vehicles.Endpoints;
using MotoGPT.Vehicles.Api.Features.Reservations.Endpoints;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations
builder.AddServiceDefaults();

// Add PostgreSQL DbContext - connection name must match AppHost database resource name
builder.AddNpgsqlDbContext<VehiclesDbContext>("vehicles-db");

// Add services to the container
builder.Services.AddProblemDetails();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddHandlers();

// Configure OpenAPI with Scalar
builder.Services.AddOpenApi();

builder.Services.AddCors();

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseExceptionHandler();

// Note: Migrations and seeding are handled by MotoGPT.MigrationService
// The API waits for the migration service to complete before starting

// Map OpenAPI in development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Configure CORS for OpenAI UI
app.UseCors(policy => policy
    .AllowAnyOrigin()
    .AllowAnyMethod()
    .AllowAnyHeader());

// Map feature endpoints
app.MapVehicleEndpoints();
app.MapReservationEndpoints();

app.MapDefaultEndpoints();

app.Run();

using Microsoft.AspNetCore.Http.HttpResults;
using MotoGPT.Vehicles.Api.Features.Vehicles.Handlers;
using MotoGPT.Vehicles.Api.Features.Vehicles.Models;
using MotoGPT.Vehicles.Api.Infrastructure.Filters;
using MotoGPT.Vehicles.Api.Shared.Models;

namespace MotoGPT.Vehicles.Api.Features.Vehicles.Endpoints;

public static class VehicleEndpoints
{
    public static RouteGroupBuilder MapVehicleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/vehicles")
            .WithTags("Vehicles");

        group.MapGet("/", SearchVehicles)
            .WithName("SearchVehicles")
            .WithSummary("Search for available vehicles")
            .AddEndpointFilter<ValidationFilter<VehicleSearchQuery>>();

        group.MapGet("/{id:int}", GetVehicleById)
            .WithName("GetVehicleById")
            .WithSummary("Get vehicle by ID");

        group.MapGet("/categories", GetCategories)
            .WithName("GetVehicleCategories")
            .WithSummary("Get all vehicle categories");

        return group;
    }

    static async Task<Results<Ok<PagedResult<VehicleDto>>, BadRequest<string>>> SearchVehicles(
        [AsParameters] VehicleSearchQuery query,
        SearchVehiclesHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(query, ct);
        return TypedResults.Ok(result);
    }

    static async Task<Results<Ok<VehicleDetailDto>, NotFound>> GetVehicleById(
        int id,
        GetVehicleByIdHandler handler,
        CancellationToken ct)
    {
        var vehicle = await handler.HandleAsync(id, ct);

        return vehicle is not null
            ? TypedResults.Ok(vehicle)
            : TypedResults.NotFound();
    }

    static async Task<Results<Ok<List<string>>, NotFound>> GetCategories(
        GetCategoriesHandler handler,
        CancellationToken ct)
    {
        var categories = await handler.HandleAsync(ct);
        return TypedResults.Ok(categories);
    }
}

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Infrastructure.Data;
using MotoGPT.Vehicles.Api.Features.Vehicles.Models;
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
            .WithSummary("Search for available vehicles");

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
        ApplicationDbContext db,
        CancellationToken ct)
    {
        var vehiclesQuery = db.Vehicles.AsQueryable();

        // Apply filters
        if (query.Category.HasValue)
            vehiclesQuery = vehiclesQuery.Where(v => v.Category == query.Category.Value);

        if (query.MinDailyRate.HasValue)
            vehiclesQuery = vehiclesQuery.Where(v => v.DailyRate >= query.MinDailyRate.Value);

        if (query.MaxDailyRate.HasValue)
            vehiclesQuery = vehiclesQuery.Where(v => v.DailyRate <= query.MaxDailyRate.Value);

        if (!string.IsNullOrWhiteSpace(query.Make))
            vehiclesQuery = vehiclesQuery.Where(v => v.Make.Contains(query.Make));

        if (!string.IsNullOrWhiteSpace(query.Location))
            vehiclesQuery = vehiclesQuery.Where(v => v.Location.Contains(query.Location));

        if (query.AvailableOnly)
            vehiclesQuery = vehiclesQuery.Where(v => v.IsAvailable);

        // Paging
        var total = await vehiclesQuery.CountAsync(ct);
        var vehicles = await vehiclesQuery
            .OrderBy(v => v.DailyRate)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(v => new VehicleDto
            {
                Id = v.Id,
                Year = v.Year,
                Make = v.Make,
                Model = v.Model,
                Category = v.Category.ToString(),
                EngineSize = v.EngineSize,
                DailyRate = v.DailyRate,
                IsAvailable = v.IsAvailable,
                Color = v.Color,
                Location = v.Location,
                ImageUrl = v.ImageUrl,
                Description = v.Description
            })
            .ToListAsync(ct);

        var result = new PagedResult<VehicleDto>
        {
            Items = vehicles,
            TotalCount = total,
            Page = query.Page,
            PageSize = query.PageSize
        };

        return TypedResults.Ok(result);
    }

    static async Task<Results<Ok<VehicleDetailDto>, NotFound>> GetVehicleById(
        int id,
        ApplicationDbContext db,
        CancellationToken ct)
    {
        var vehicle = await db.Vehicles
            .Where(v => v.Id == id)
            .Select(v => new VehicleDetailDto
            {
                Id = v.Id,
                Vin = v.Vin,
                Year = v.Year,
                Make = v.Make,
                Model = v.Model,
                Category = v.Category.ToString(),
                EngineSize = v.EngineSize,
                FuelType = v.FuelType,
                Transmission = v.Transmission,
                DailyRate = v.DailyRate,
                IsAvailable = v.IsAvailable,
                Color = v.Color,
                Location = v.Location,
                ImageUrl = v.ImageUrl,
                Description = v.Description
            })
            .FirstOrDefaultAsync(ct);

        return vehicle is not null
            ? TypedResults.Ok(vehicle)
            : TypedResults.NotFound();
    }

    static Results<Ok<List<string>>, NotFound> GetCategories()
    {
        var categories = Enum.GetNames<VehicleCategory>().ToList();
        return TypedResults.Ok(categories);
    }
}

using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Infrastructure.Data;
using MotoGPT.Vehicles.Api.Features.Vehicles.Models;
using MotoGPT.Vehicles.Api.Shared.Models;
using MotoGPT.Vehicles.Api.Shared.Abstractions;

namespace MotoGPT.Vehicles.Api.Features.Vehicles.Handlers;

public class SearchVehiclesHandler(VehiclesDbContext db) : IHandler<VehicleSearchQuery, PagedResult<VehicleDto>>
{
    public async Task<PagedResult<VehicleDto>> HandleAsync(
        VehicleSearchQuery query,
        CancellationToken ct = default)
    {
        var vehiclesQuery = BuildQuery(query);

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

        return new PagedResult<VehicleDto>
        {
            Items = vehicles,
            TotalCount = total,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    private IQueryable<Vehicle> BuildQuery(VehicleSearchQuery query)
    {
        var vehiclesQuery = db.Vehicles.AsQueryable();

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

        return vehiclesQuery;
    }
}

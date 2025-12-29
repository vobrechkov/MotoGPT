using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Infrastructure.Data;
using MotoGPT.Vehicles.Api.Features.Vehicles.Models;
using MotoGPT.Vehicles.Api.Shared.Models;
using MotoGPT.Vehicles.Api.Shared.Abstractions;

namespace MotoGPT.Vehicles.Api.Features.Vehicles.Handlers;

public class SearchVehiclesHandler(VehiclesDbContext db) : IHandler<VehicleSearchQuery, PagedResult<VehicleDto>>
{
    private const double EarthRadiusKm = 6371.0;
    private const double DefaultRadiusKm = 50;
    private const double DegToRad = Math.PI / 180.0;

    public async Task<PagedResult<VehicleDto>> HandleAsync(
        VehicleSearchQuery query,
        CancellationToken ct = default)
    {
        var hasCoordinates = query.Latitude.HasValue && query.Longitude.HasValue;
        var radiusKm = query.RadiusKm > 0 ? query.RadiusKm : DefaultRadiusKm;
        var vehiclesQuery = BuildQuery(query, skipLocationFilter: hasCoordinates);

        if (hasCoordinates)
        {
            var latitude = query.Latitude!.Value;
            var longitude = query.Longitude!.Value;

            var vehiclesWithDistance = vehiclesQuery
                .Where(v => v.Latitude.HasValue && v.Longitude.HasValue)
                .Select(v => new
                {
                    Vehicle = v,
                    DistanceKm = 2 * EarthRadiusKm *
                                 Math.Asin(Math.Min(1,
                                     Math.Sqrt(
                                         Math.Pow(Math.Sin(((v.Latitude!.Value - latitude) * DegToRad) / 2), 2) +
                                         Math.Cos(latitude * DegToRad) *
                                         Math.Cos(v.Latitude!.Value * DegToRad) *
                                         Math.Pow(Math.Sin(((v.Longitude!.Value - longitude) * DegToRad) / 2), 2)
                                     )))
                })
                .Where(x => x.DistanceKm <= radiusKm);

            var totalWithDistance = await vehiclesWithDistance.CountAsync(ct);
            var vehiclesWithPaging = await vehiclesWithDistance
                .OrderBy(x => x.DistanceKm)
                .ThenBy(x => x.Vehicle.DailyRate)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(x => new VehicleDto
                {
                    Id = x.Vehicle.Id,
                    Year = x.Vehicle.Year,
                    Make = x.Vehicle.Make,
                    Model = x.Vehicle.Model,
                    Category = x.Vehicle.Category.ToString(),
                    EngineSize = x.Vehicle.EngineSize,
                    DailyRate = x.Vehicle.DailyRate,
                    IsAvailable = x.Vehicle.IsAvailable,
                    Color = x.Vehicle.Color,
                    Location = x.Vehicle.Location,
                    Latitude = x.Vehicle.Latitude,
                    Longitude = x.Vehicle.Longitude,
                    DistanceKm = Math.Round(x.DistanceKm, 1),
                    ImageUrl = x.Vehicle.ImageUrl,
                    Description = x.Vehicle.Description
                })
                .ToListAsync(ct);

            return new PagedResult<VehicleDto>
            {
                Items = vehiclesWithPaging,
                TotalCount = totalWithDistance,
                Page = query.Page,
                PageSize = query.PageSize
            };
        }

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
                Latitude = v.Latitude,
                Longitude = v.Longitude,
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

    private IQueryable<Vehicle> BuildQuery(VehicleSearchQuery query, bool skipLocationFilter = false)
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

        if (!skipLocationFilter && !string.IsNullOrWhiteSpace(query.Location))
            vehiclesQuery = vehiclesQuery.Where(v => v.Location.Contains(query.Location));

        if (query.AvailableOnly)
            vehiclesQuery = vehiclesQuery.Where(v => v.IsAvailable);

        return vehiclesQuery;
    }
}

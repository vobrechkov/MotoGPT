using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Infrastructure.Data;
using MotoGPT.Vehicles.Api.Features.Vehicles.Models;
using MotoGPT.Vehicles.Api.Shared.Abstractions;

namespace MotoGPT.Vehicles.Api.Features.Vehicles.Handlers;

public class GetVehicleByIdHandler(VehiclesDbContext db) : IHandler<int, VehicleDetailDto?>
{
    public async Task<VehicleDetailDto?> HandleAsync(int id, CancellationToken ct = default)
    {
        return await db.Vehicles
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
                Latitude = v.Latitude,
                Longitude = v.Longitude,
                ImageUrl = v.ImageUrl,
                Description = v.Description
            })
            .FirstOrDefaultAsync(ct);
    }
}

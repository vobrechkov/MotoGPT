using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Infrastructure.Data;
using MotoGPT.Vehicles.Api.Features.Reservations.Models;
using MotoGPT.Vehicles.Api.Shared.Abstractions;

namespace MotoGPT.Vehicles.Api.Features.Reservations.Handlers;

public class GetReservationByIdHandler(VehiclesDbContext db) : IHandler<int, ReservationDto?>
{
    public async Task<ReservationDto?> HandleAsync(int id, CancellationToken ct = default)
    {
        return await db.Reservations
            .Include(r => r.Vehicle)
            .Where(r => r.Id == id)
            .Select(r => new ReservationDto
            {
                Id = r.Id,
                VehicleId = r.VehicleId,
                VehicleName = $"{r.Vehicle.Year} {r.Vehicle.Make} {r.Vehicle.Model}",
                CustomerName = r.CustomerName,
                CustomerEmail = r.CustomerEmail,
                CustomerPhone = r.CustomerPhone,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                TotalCost = r.TotalCost,
                Status = r.Status.ToString(),
                CreatedAt = r.CreatedAt
            })
            .FirstOrDefaultAsync(ct);
    }
}

using FluentResults;
using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Infrastructure.Data;
using MotoGPT.Vehicles.Api.Features.Reservations.Models;
using MotoGPT.Vehicles.Api.Shared.Abstractions;

namespace MotoGPT.Vehicles.Api.Features.Reservations.Handlers;

public class CancelReservationHandler(VehiclesDbContext db) : IHandler<int, Result<ReservationDto>>
{
    public async Task<Result<ReservationDto>> HandleAsync(int id, CancellationToken ct = default)
    {
        var reservation = await db.Reservations
            .Include(r => r.Vehicle)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (reservation is null)
            return Result.Fail(new NotFoundError());

        if (reservation.Status == ReservationStatus.Cancelled)
            return Result.Fail("Reservation is already cancelled");

        if (reservation.Status == ReservationStatus.Completed)
            return Result.Fail("Cannot cancel a completed reservation");

        reservation.Status = ReservationStatus.Cancelled;
        reservation.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        var dto = new ReservationDto
        {
            Id = reservation.Id,
            VehicleId = reservation.VehicleId,
            VehicleName = $"{reservation.Vehicle.Year} {reservation.Vehicle.Make} {reservation.Vehicle.Model}",
            CustomerName = reservation.CustomerName,
            CustomerEmail = reservation.CustomerEmail,
            CustomerPhone = reservation.CustomerPhone,
            StartDate = reservation.StartDate,
            EndDate = reservation.EndDate,
            TotalCost = reservation.TotalCost,
            Status = reservation.Status.ToString(),
            CreatedAt = reservation.CreatedAt
        };

        return Result.Ok(dto);
    }
}

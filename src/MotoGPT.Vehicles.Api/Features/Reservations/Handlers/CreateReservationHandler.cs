using FluentResults;
using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Infrastructure.Data;
using MotoGPT.Vehicles.Api.Features.Reservations.Models;
using MotoGPT.Vehicles.Api.Shared.Abstractions;

namespace MotoGPT.Vehicles.Api.Features.Reservations.Handlers;

public class CreateReservationHandler(VehiclesDbContext db) : IHandler<CreateReservationRequest, Result<ReservationDto>>
{
    public async Task<Result<ReservationDto>> HandleAsync(
        CreateReservationRequest request,
        CancellationToken ct = default)
    {
        // Check vehicle exists and is available
        var vehicle = await db.Vehicles
            .FirstOrDefaultAsync(v => v.Id == request.VehicleId, ct);

        if (vehicle is null)
            return Result.Fail(new NotFoundError());

        if (!vehicle.IsAvailable)
            return Result.Fail("Vehicle is not available");

        // Check for date conflicts
        var hasConflict = await db.Reservations
            .AnyAsync(r => r.VehicleId == request.VehicleId
                && r.Status != ReservationStatus.Cancelled
                && ((request.StartDate >= r.StartDate && request.StartDate < r.EndDate)
                    || (request.EndDate > r.StartDate && request.EndDate <= r.EndDate)
                    || (request.StartDate <= r.StartDate && request.EndDate >= r.EndDate)), ct);

        if (hasConflict)
            return Result.Fail("Vehicle is already reserved for the selected dates");

        // Calculate total cost
        var days = (request.EndDate - request.StartDate).Days;
        if (days < 1)
            return Result.Fail("End date must be after start date");

        var totalCost = vehicle.DailyRate * days;

        // Create reservation
        var reservation = new Reservation
        {
            VehicleId = request.VehicleId,
            CustomerName = request.CustomerName,
            CustomerEmail = request.CustomerEmail,
            CustomerPhone = request.CustomerPhone,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            TotalCost = totalCost,
            Status = ReservationStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        db.Reservations.Add(reservation);
        await db.SaveChangesAsync(ct);

        var dto = new ReservationDto
        {
            Id = reservation.Id,
            VehicleId = reservation.VehicleId,
            VehicleName = $"{vehicle.Year} {vehicle.Make} {vehicle.Model}",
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

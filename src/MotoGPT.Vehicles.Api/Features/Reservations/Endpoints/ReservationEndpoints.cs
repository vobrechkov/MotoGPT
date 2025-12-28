using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using MotoGPT.Vehicles.Api.Infrastructure.Data;
using MotoGPT.Vehicles.Api.Infrastructure.Filters;
using MotoGPT.Vehicles.Api.Features.Reservations.Models;

namespace MotoGPT.Vehicles.Api.Features.Reservations.Endpoints;

public static class ReservationEndpoints
{
    public static RouteGroupBuilder MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reservations")
            .WithTags("Reservations");

        group.MapPost("/", CreateReservation)
            .WithName("CreateReservation")
            .WithSummary("Create a new test drive reservation")
            .AddEndpointFilter<ValidationFilter<CreateReservationRequest>>();

        group.MapGet("/{id:int}", GetReservationById)
            .WithName("GetReservationById")
            .WithSummary("Get reservation by ID");

        group.MapPut("/{id:int}/cancel", CancelReservation)
            .WithName("CancelReservation")
            .WithSummary("Cancel a reservation");

        return group;
    }

    static async Task<Results<Created<ReservationDto>, BadRequest<string>, NotFound>> CreateReservation(
        CreateReservationRequest request,
        ApplicationDbContext db,
        CancellationToken ct)
    {
        // Check vehicle exists and is available
        var vehicle = await db.Vehicles
            .FirstOrDefaultAsync(v => v.Id == request.VehicleId, ct);

        if (vehicle is null)
            return TypedResults.NotFound();

        if (!vehicle.IsAvailable)
            return TypedResults.BadRequest("Vehicle is not available");

        // Check for date conflicts
        var hasConflict = await db.Reservations
            .AnyAsync(r => r.VehicleId == request.VehicleId
                && r.Status != ReservationStatus.Cancelled
                && ((request.StartDate >= r.StartDate && request.StartDate < r.EndDate)
                    || (request.EndDate > r.StartDate && request.EndDate <= r.EndDate)
                    || (request.StartDate <= r.StartDate && request.EndDate >= r.EndDate)), ct);

        if (hasConflict)
            return TypedResults.BadRequest("Vehicle is already reserved for the selected dates");

        // Calculate total cost
        var days = (request.EndDate - request.StartDate).Days;
        if (days < 1)
            return TypedResults.BadRequest("End date must be after start date");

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

        return TypedResults.Created($"/api/reservations/{dto.Id}", dto);
    }

    static async Task<Results<Ok<ReservationDto>, NotFound>> GetReservationById(
        int id,
        ApplicationDbContext db,
        CancellationToken ct)
    {
        var reservation = await db.Reservations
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

        return reservation is not null
            ? TypedResults.Ok(reservation)
            : TypedResults.NotFound();
    }

    static async Task<Results<Ok<ReservationDto>, NotFound, BadRequest<string>>> CancelReservation(
        int id,
        ApplicationDbContext db,
        CancellationToken ct)
    {
        var reservation = await db.Reservations
            .Include(r => r.Vehicle)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (reservation is null)
            return TypedResults.NotFound();

        if (reservation.Status == ReservationStatus.Cancelled)
            return TypedResults.BadRequest("Reservation is already cancelled");

        if (reservation.Status == ReservationStatus.Completed)
            return TypedResults.BadRequest("Cannot cancel a completed reservation");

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

        return TypedResults.Ok(dto);
    }
}

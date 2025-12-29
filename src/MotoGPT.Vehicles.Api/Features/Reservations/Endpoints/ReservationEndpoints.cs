using FluentResults;
using Microsoft.AspNetCore.Http.HttpResults;
using MotoGPT.Vehicles.Api.Infrastructure.Extensions;
using MotoGPT.Vehicles.Api.Infrastructure.Filters;
using MotoGPT.Vehicles.Api.Features.Reservations.Handlers;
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

    static async Task<Results<Created<ReservationDto>, NotFound, BadRequest<string>>> CreateReservation(
        CreateReservationRequest request,
        CreateReservationHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(request, ct);
        return result.ToCreatedResult(dto => $"/api/reservations/{dto.Id}");
    }

    static async Task<Results<Ok<ReservationDto>, NotFound>> GetReservationById(
        int id,
        GetReservationByIdHandler handler,
        CancellationToken ct)
    {
        var reservation = await handler.HandleAsync(id, ct);

        return reservation is not null
            ? TypedResults.Ok(reservation)
            : TypedResults.NotFound();
    }

    static async Task<Results<Ok<ReservationDto>, NotFound, BadRequest<string>>> CancelReservation(
        int id,
        CancelReservationHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(id, ct);
        return result.ToOkResult();
    }
}

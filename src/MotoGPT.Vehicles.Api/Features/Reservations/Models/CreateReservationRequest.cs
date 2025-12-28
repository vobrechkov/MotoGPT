namespace MotoGPT.Vehicles.Api.Features.Reservations.Models;

public record CreateReservationRequest
{
    public int VehicleId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
}

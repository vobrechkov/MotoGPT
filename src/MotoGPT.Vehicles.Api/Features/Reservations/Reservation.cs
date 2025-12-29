using MotoGPT.Vehicles.Api.Features.Vehicles;

namespace MotoGPT.Vehicles.Api.Features.Reservations;

public class Reservation
{
    public int Id { get; set; }

    // Vehicle Reference
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    // Customer Info (No auth for MVP - simple fields)
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;

    // Reservation Details
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    // Pricing
    public decimal TotalCost { get; set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public enum ReservationStatus
{
    Pending,
    Confirmed,
    Cancelled,
    Completed
}

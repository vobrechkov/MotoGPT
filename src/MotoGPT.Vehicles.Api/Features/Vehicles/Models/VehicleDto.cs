namespace MotoGPT.Vehicles.Api.Features.Vehicles.Models;

public record VehicleDto
{
    public int Id { get; init; }
    public int Year { get; init; }
    public string Make { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public int EngineSize { get; init; }
    public decimal DailyRate { get; init; }
    public bool IsAvailable { get; init; }
    public string Color { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public double? DistanceKm { get; init; }
    public string? ImageUrl { get; init; }
    public string? Description { get; init; }
}

namespace MotoGPT.Vehicles.Api.Features.Vehicles.Models;

public record VehicleDetailDto
{
    public int Id { get; init; }
    public string Vin { get; init; } = string.Empty;
    public int Year { get; init; }
    public string Make { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public int EngineSize { get; init; }
    public string FuelType { get; init; } = string.Empty;
    public string Transmission { get; init; } = string.Empty;
    public decimal DailyRate { get; init; }
    public bool IsAvailable { get; init; }
    public string Color { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public string? ImageUrl { get; init; }
    public string? Description { get; init; }
}

namespace MotoGPT.Vehicles.Mcp.Models;

public enum VehicleCategory
{
    Sport,
    Cruiser,
    Touring,
    Adventure,
    Standard,
    Scooter
}

public sealed record VehicleSearchRequest
{
    public VehicleCategory? Category { get; init; }
    public decimal? MinDailyRate { get; init; }
    public decimal? MaxDailyRate { get; init; }
    public string? Make { get; init; }
    public string? Location { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public double? RadiusKm { get; init; }
}

public sealed record VehicleSearchResponse
{
    public List<VehicleSummary> Items { get; init; } = new();
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages { get; init; }
}

public sealed record VehicleSummary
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

public sealed record VehicleDetail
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

public sealed record CreateReservationRequest
{
    public int VehicleId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
}

public sealed record ReservationResponse
{
    public int Id { get; init; }
    public int VehicleId { get; init; }
    public string VehicleName { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public decimal TotalCost { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}

public sealed record ApiResult<T>(bool IsSuccess, T? Data, string? ErrorMessage)
{
    public static ApiResult<T> Failure(string message) => new(false, default, message);

    public static ApiResult<T> FromSuccess(T value) => new(true, value, null);
}

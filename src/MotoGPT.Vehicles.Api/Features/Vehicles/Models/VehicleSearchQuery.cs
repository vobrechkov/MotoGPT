namespace MotoGPT.Vehicles.Api.Features.Vehicles.Models;

public record VehicleSearchQuery(
    VehicleCategory? Category = null,
    decimal? MinDailyRate = null,
    decimal? MaxDailyRate = null,
    string? Make = null,
    string? Location = null,
    bool AvailableOnly = true,
    int Page = 1,
    int PageSize = 10
);

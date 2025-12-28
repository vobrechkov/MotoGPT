using ModelContextProtocol.Server;
using MotoGPT.Vehicles.Mcp.Models;
using System.ComponentModel;
using System.Text;

namespace MotoGPT.Vehicles.Mcp.Tools;

[McpServerToolType]
public sealed class VehicleTools
{
    [McpServerTool(Name = "search-vehicles"), Description("Search for available motorcycles and vehicles for test drives. Returns a list of vehicles matching the criteria.")]
    public static async Task<string> SearchVehicles(
        VehiclesApiClient apiClient,
        [Description("Vehicle category to filter by")] VehicleCategory? category = null,
        [Description("Minimum daily rental rate in dollars")] decimal? minDailyRate = null,
        [Description("Maximum daily rental rate in dollars")] decimal? maxDailyRate = null,
        [Description("Vehicle manufacturer (e.g., Yamaha, Honda, Kawasaki, Harley-Davidson, BMW)")] string? make = null,
        [Description("Location/city (e.g., San Jose, San Francisco, Los Angeles)")] string? location = null,
        CancellationToken cancellationToken = default)
    {
        var result = await apiClient.SearchVehiclesAsync(
            new VehicleSearchRequest
            {
                Category = category,
                MinDailyRate = minDailyRate,
                MaxDailyRate = maxDailyRate,
                Make = make,
                Location = location
            },
            cancellationToken);

        if (!result.IsSuccess || result.Data is null)
        {
            return $"Failed to search vehicles: {result.ErrorMessage ?? "Unknown error"}";
        }

        return FormatSearchResult(result.Data);
    }

    [McpServerTool(Name = "get-vehicle-details"), Description("Get detailed specifications and information about a specific vehicle by ID")]
    public static async Task<string> GetVehicleDetails(
        VehiclesApiClient apiClient,
        [Description("The unique ID of the vehicle")] int vehicleId,
        CancellationToken cancellationToken = default)
    {
        var result = await apiClient.GetVehicleDetailsAsync(vehicleId, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
        {
            return result.ErrorMessage ?? $"Vehicle with ID {vehicleId} not found.";
        }

        return FormatVehicleDetails(result.Data);
    }

    [McpServerTool(Name = "create-reservation"), Description("Create a test drive reservation for a vehicle. Books the vehicle for the specified dates.")]
    public static async Task<string> CreateReservation(
        VehiclesApiClient apiClient,
        [Description("ID of the vehicle to reserve")] int vehicleId,
        [Description("Customer full name")] string customerName,
        [Description("Customer email address")] string customerEmail,
        [Description("Customer phone number")] string customerPhone,
        [Description("Reservation start date (YYYY-MM-DD)")] string startDate,
        [Description("Reservation end date (YYYY-MM-DD)")] string endDate,
        CancellationToken cancellationToken = default)
    {
        if (!DateOnly.TryParse(startDate, out var parsedStart))
        {
            return "Invalid startDate. Use YYYY-MM-DD.";
        }

        if (!DateOnly.TryParse(endDate, out var parsedEnd))
        {
            return "Invalid endDate. Use YYYY-MM-DD.";
        }

        var request = new CreateReservationRequest
        {
            VehicleId = vehicleId,
            CustomerName = customerName,
            CustomerEmail = customerEmail,
            CustomerPhone = customerPhone,
            StartDate = parsedStart.ToDateTime(TimeOnly.MinValue),
            EndDate = parsedEnd.ToDateTime(TimeOnly.MinValue)
        };

        var result = await apiClient.CreateReservationAsync(request, cancellationToken);
        if (!result.IsSuccess || result.Data is null)
        {
            return $"Failed to create reservation: {result.ErrorMessage ?? "Unknown error"}";
        }

        return FormatReservationConfirmation(result.Data);
    }

    private static string FormatSearchResult(VehicleSearchResponse response)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Found {response.TotalCount} vehicles. Showing page {response.Page} of {response.TotalPages}.");
        builder.AppendLine();

        foreach (var vehicle in response.Items)
        {
            builder.AppendLine($"🏍️ {vehicle.Year} {vehicle.Make} {vehicle.Model}");
            builder.AppendLine($"   Category: {vehicle.Category} | Engine: {vehicle.EngineSize}cc | Color: {vehicle.Color}");
            builder.AppendLine($"   Daily Rate: ${vehicle.DailyRate} | Location: {vehicle.Location}");
            builder.AppendLine($"   Available: {(vehicle.IsAvailable ? "✅ Yes" : "❌ No")}");
            builder.AppendLine($"   ID: {vehicle.Id}");

            if (!string.IsNullOrWhiteSpace(vehicle.Description))
            {
                builder.AppendLine($"   {vehicle.Description}");
            }

            builder.AppendLine();
        }

        return builder.ToString().TrimEnd();
    }

    private static string FormatVehicleDetails(VehicleDetail vehicle)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"🏍️ {vehicle.Year} {vehicle.Make} {vehicle.Model}");
        builder.AppendLine();
        builder.AppendLine("📋 Specifications:");
        builder.AppendLine($"   VIN: {vehicle.Vin}");
        builder.AppendLine($"   Category: {vehicle.Category}");
        builder.AppendLine($"   Engine Size: {vehicle.EngineSize}cc");
        builder.AppendLine($"   Fuel Type: {vehicle.FuelType}");
        builder.AppendLine($"   Transmission: {vehicle.Transmission}");
        builder.AppendLine($"   Color: {vehicle.Color}");
        builder.AppendLine();
        builder.AppendLine("💰 Pricing & Availability:");
        builder.AppendLine($"   Daily Rate: ${vehicle.DailyRate}");
        builder.AppendLine($"   Available: {(vehicle.IsAvailable ? "✅ Yes" : "❌ No")}");
        builder.AppendLine($"   Location: {vehicle.Location}");
        builder.AppendLine();
        builder.AppendLine("📝 Description:");
        builder.Append(vehicle.Description ?? "No description available.");

        return builder.ToString();
    }

    private static string FormatReservationConfirmation(ReservationResponse reservation)
    {
        var builder = new StringBuilder();
        builder.AppendLine("✅ Reservation created successfully!");
        builder.AppendLine();
        builder.AppendLine("📋 Reservation Details:");
        builder.AppendLine($"   Reservation ID: {reservation.Id}");
        builder.AppendLine($"   Vehicle: {reservation.VehicleName}");
        builder.AppendLine($"   Customer: {reservation.CustomerName}");
        builder.AppendLine($"   Email: {reservation.CustomerEmail}");
        builder.AppendLine($"   Phone: {reservation.CustomerPhone}");
        builder.AppendLine($"   Dates: {reservation.StartDate:yyyy-MM-dd} to {reservation.EndDate:yyyy-MM-dd}");
        builder.AppendLine($"   Total Cost: ${reservation.TotalCost}");
        builder.AppendLine($"   Status: {reservation.Status}");
        builder.AppendLine();
        builder.Append($"Please save your reservation ID: {reservation.Id}");

        return builder.ToString();
    }
}

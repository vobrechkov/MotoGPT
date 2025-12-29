using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using MotoGPT.Vehicles.Mcp.Models;

namespace MotoGPT.Vehicles.Mcp.Tools;

[McpServerToolType]
public sealed class VehicleTools
{
    public static JsonSerializerOptions SerializerOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver()
    };

    private const string WidgetTemplateUri = WidgetResourceProvider.WidgetTemplateUri;

    [McpServerTool(Name = "search-vehicles")]
    [McpMeta("openai/outputTemplate", WidgetTemplateUri)]
    [McpMeta("openai/widgetAccessible", true)]
    [McpMeta("openai/toolInvocation/invoking", "Searching vehicles")]
    [McpMeta("openai/toolInvocation/invoked", "Vehicle results")]
    [Description("Search for available motorcycles and vehicles for test drives, optionally filtered by price, category, and proximity to a provided latitude/longitude.")]
    public static async Task<CallToolResult> SearchVehicles(
        VehiclesApiClient apiClient,
        [Description("Vehicle category to filter by")] VehicleCategory? category = null,
        [Description("Minimum daily rental rate in dollars")] decimal? minDailyRate = null,
        [Description("Maximum daily rental rate in dollars")] decimal? maxDailyRate = null,
        [Description("Vehicle manufacturer (e.g., Yamaha, Honda, Kawasaki, Harley-Davidson, BMW)")] string? make = null,
        [Description("Location/city (e.g., San Jose, San Francisco, Los Angeles)")] string? location = null,
        [Description("Latitude for proximity search (decimal degrees)")] double? latitude = null,
        [Description("Longitude for proximity search (decimal degrees)")] double? longitude = null,
        [Description("Search radius in kilometers (defaults to 50km when using coordinates)")] double? radiusKm = null,
        CancellationToken cancellationToken = default)
    {
        var result = await apiClient.SearchVehiclesAsync(
            new VehicleSearchRequest
            {
                Category = category,
                MinDailyRate = minDailyRate,
                MaxDailyRate = maxDailyRate,
                Make = make,
                Location = location,
                Latitude = latitude,
                Longitude = longitude,
                RadiusKm = radiusKm
            },
            cancellationToken);

        if (!result.IsSuccess || result.Data is null)
        {
            return ErrorResult($"Failed to search vehicles: {result.ErrorMessage ?? "Unknown error"}", "Searching vehicles", "Vehicle results", readOnly: true);
        }

        var summary = $"Found {result.Data.TotalCount} vehicles. Showing page {result.Data.Page} of {result.Data.TotalPages}.";
        var structured = new
        {
            vehicles = result.Data.Items.Select(ToVehicleDto).ToList(),
            totalCount = result.Data.TotalCount,
            page = result.Data.Page,
            totalPages = result.Data.TotalPages,
            query = new { category, minDailyRate, maxDailyRate, make, location, latitude, longitude, radiusKm },
            message = summary
        };

        return new CallToolResult
        {
            Content =
            [
                new TextContentBlock { Text = summary, Meta = WidgetMeta("Searching vehicles", "Vehicle results", readOnly: true) }
            ],
            StructuredContent = JsonSerializer.SerializeToNode(structured, SerializerOptions),
            Meta = WidgetMeta("Searching vehicles", "Vehicle results", readOnly: true)
        };
    }

    [McpServerTool(Name = "get-vehicle-details")]
    [McpMeta("openai/outputTemplate", WidgetTemplateUri)]
    [McpMeta("openai/widgetAccessible", true)]
    [McpMeta("openai/toolInvocation/invoking", "Fetching vehicle details")]
    [McpMeta("openai/toolInvocation/invoked", "Vehicle details")]
    [Description("Get detailed specifications and information about a specific vehicle by ID")]
    public static async Task<CallToolResult> GetVehicleDetails(
        VehiclesApiClient apiClient,
        [Description("The unique ID of the vehicle")] int vehicleId,
        CancellationToken cancellationToken = default)
    {
        var result = await apiClient.GetVehicleDetailsAsync(vehicleId, cancellationToken);

        if (!result.IsSuccess || result.Data is null)
        {
            return ErrorResult(result.ErrorMessage ?? $"Vehicle with ID {vehicleId} not found.", "Fetching vehicle details", "Vehicle details", readOnly: true);
        }

        var details = result.Data;
        var title = $"{details.Year} {details.Make} {details.Model}";

        return new CallToolResult
        {
            Content =
            [
                new TextContentBlock { Text = title }
            ],
            StructuredContent = JsonSerializer.SerializeToNode(details, SerializerOptions),
            Meta = WidgetMeta("Fetching vehicle details", "Vehicle details", readOnly: true)
        };
    }

    [McpServerTool(Name = "create-reservation")]
    [McpMeta("openai/outputTemplate", WidgetTemplateUri)]
    [McpMeta("openai/widgetAccessible", true)]
    [McpMeta("openai/toolInvocation/invoking", "Submitting reservation")]
    [McpMeta("openai/toolInvocation/invoked", "Reservation confirmed")]
    [Description("Create a test drive reservation for a vehicle. Books the vehicle for the specified dates.")]
    public static async Task<CallToolResult> CreateReservation(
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
            return ErrorResult("Invalid startDate. Use YYYY-MM-DD.", "Submitting reservation", "Reservation failed", destructive: true);
        }

        if (!DateOnly.TryParse(endDate, out var parsedEnd))
        {
            return ErrorResult("Invalid endDate. Use YYYY-MM-DD.", "Submitting reservation", "Reservation failed", destructive: true);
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
            return ErrorResult($"Failed to create reservation: {result.ErrorMessage ?? "Unknown error"}", "Submitting reservation", "Reservation failed", destructive: true);
        }

        var message = $"Reservation #{result.Data.Id} confirmed for {result.Data.VehicleName}";
        return new CallToolResult
        {
            Content =
            [
                new TextContentBlock { Text = message, Meta = WidgetMeta("Submitting reservation", "Reservation confirmed", destructive: true) }
            ],
            StructuredContent = JsonSerializer.SerializeToNode(new
            {
                reservation = result.Data,
                message
            }, SerializerOptions),
            Meta = WidgetMeta("Submitting reservation", "Reservation confirmed", destructive: true)
        };
    }

    private static JsonObject WidgetMeta(string invoking, string invoked, bool readOnly = false, bool destructive = false, bool openWorld = false) => new()
    {
        ["openai/outputTemplate"] = WidgetTemplateUri,
        ["openai/toolInvocation/invoking"] = invoking,
        ["openai/toolInvocation/invoked"] = invoked,
        ["openai/widgetAccessible"] = true,
        ["readOnlyHint"] = readOnly,
        ["destructiveHint"] = destructive,
        ["openWorldHint"] = openWorld,
    };

    private static JsonNode ToVehicleDto(VehicleSummary vehicle) =>
        JsonSerializer.SerializeToNode(new
        {
            vehicle.Id,
            vehicle.Year,
            vehicle.Make,
            vehicle.Model,
            vehicle.Category,
            vehicle.EngineSize,
            vehicle.DailyRate,
            vehicle.Color,
            vehicle.Location,
            vehicle.Latitude,
            vehicle.Longitude,
            vehicle.DistanceKm,
            vehicle.ImageUrl,
            vehicle.Description,
            vehicle.IsAvailable
        }, SerializerOptions)!;

    private static CallToolResult ErrorResult(string message, string invoking, string invoked, bool readOnly = false, bool destructive = false, bool openWorld = false) => new()
    {
        Content =
        [
            new TextContentBlock { Text = message, Meta = WidgetMeta(invoking, invoked, readOnly, destructive, openWorld) }
        ],
        IsError = true,
        Meta = WidgetMeta(invoking, invoked, readOnly, destructive, openWorld)
    };
}

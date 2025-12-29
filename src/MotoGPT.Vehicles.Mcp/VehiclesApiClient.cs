using System.Text;
using System.Text.Json;
using System.Globalization;
using MotoGPT.Vehicles.Mcp.Models;

namespace MotoGPT.Vehicles.Mcp;

public sealed class VehiclesApiClient
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _serializerOptions;

    public VehiclesApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _serializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task<ApiResult<VehicleSearchResponse>> SearchVehiclesAsync(
        VehicleSearchRequest request,
        CancellationToken cancellationToken)
    {
        var query = BuildQueryString(request);
        using var response = await _httpClient.GetAsync($"/api/vehicles{query}", cancellationToken);
        return await ReadResponseAsync<VehicleSearchResponse>(response, cancellationToken, "search vehicles");
    }

    public async Task<ApiResult<VehicleDetail>> GetVehicleDetailsAsync(
        int vehicleId,
        CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync($"/api/vehicles/{vehicleId}", cancellationToken);
        return await ReadResponseAsync<VehicleDetail>(response, cancellationToken, $"get vehicle {vehicleId}");
    }

    public async Task<ApiResult<ReservationResponse>> CreateReservationAsync(
        CreateReservationRequest request,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(request, _serializerOptions);
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync("/api/reservations", content, cancellationToken);
        return await ReadResponseAsync<ReservationResponse>(response, cancellationToken, "create reservation");
    }

    private async Task<ApiResult<T>> ReadResponseAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken,
        string actionDescription)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var message = ExtractErrorMessage(body) ?? response.ReasonPhrase ?? "Request failed";
            return ApiResult<T>.Failure(message);
        }

        var data = JsonSerializer.Deserialize<T>(body, _serializerOptions);
        if (data is null)
        {
            return ApiResult<T>.Failure($"Unable to parse response for {actionDescription}.");
        }

        return ApiResult<T>.FromSuccess(data);
    }

    private static string? ExtractErrorMessage(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var builder = new StringBuilder();
                foreach (var property in errors.EnumerateObject())
                {
                    var value = property.Value.ValueKind == JsonValueKind.Array
                        ? string.Join("; ", property.Value.EnumerateArray()
                            .Select(element => element.GetString())
                            .Where(text => !string.IsNullOrWhiteSpace(text)))
                        : property.Value.ToString();

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        builder.AppendLine($"{property.Name}: {value}");
                    }
                }

                if (builder.Length > 0)
                {
                    return builder.ToString().Trim();
                }
            }

            if (root.TryGetProperty("title", out var titleProperty) &&
                titleProperty.GetString() is { Length: > 0 } title)
            {
                if (root.TryGetProperty("detail", out var detailProperty) &&
                    detailProperty.GetString() is { Length: > 0 } detail)
                {
                    return $"{title}: {detail}";
                }

                return title;
            }

            if (root.ValueKind == JsonValueKind.String)
            {
                return root.GetString();
            }
        }
        catch (JsonException)
        {
            // Ignore parsing errors from error payloads
        }

        return null;
    }

    private static string BuildQueryString(VehicleSearchRequest request)
    {
        var parameters = new List<string>();

        if (request.Category is not null)
        {
            parameters.Add($"category={Uri.EscapeDataString(request.Category.Value.ToString())}");
        }

        if (request.MinDailyRate.HasValue)
        {
            parameters.Add($"minDailyRate={request.MinDailyRate.Value.ToString(CultureInfo.InvariantCulture)}");
        }

        if (request.MaxDailyRate.HasValue)
        {
            parameters.Add($"maxDailyRate={request.MaxDailyRate.Value.ToString(CultureInfo.InvariantCulture)}");
        }

        if (!string.IsNullOrWhiteSpace(request.Make))
        {
            parameters.Add($"make={Uri.EscapeDataString(request.Make)}");
        }

        if (!string.IsNullOrWhiteSpace(request.Location))
        {
            parameters.Add($"location={Uri.EscapeDataString(request.Location)}");
        }

        if (request.Latitude.HasValue && request.Longitude.HasValue)
        {
            parameters.Add($"latitude={request.Latitude.Value.ToString(CultureInfo.InvariantCulture)}");
            parameters.Add($"longitude={request.Longitude.Value.ToString(CultureInfo.InvariantCulture)}");

            if (request.RadiusKm.HasValue)
            {
                parameters.Add($"radiusKm={request.RadiusKm.Value.ToString(CultureInfo.InvariantCulture)}");
            }
        }

        return parameters.Count == 0
            ? string.Empty
            : $"?{string.Join("&", parameters)}";
    }
}

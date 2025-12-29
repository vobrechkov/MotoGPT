using System.Net.Http.Json;
using System.Text.Json;
using MotoGPT.Vehicles.Api.Features.Vehicles.Models;
using MotoGPT.Vehicles.Api.Shared.Models;

namespace MotoGPT.Tests;

public class VehicleEndpointTests
{
    [Fact]
    public async Task SearchVehicles_ReturnsPagedResults()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        var response = await httpClient.GetAsync("/api/vehicles", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonSerializer.Deserialize<PagedResult<VehicleDto>>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.NotNull(result);
        Assert.True(result.TotalCount > 0);
        Assert.NotEmpty(result.Items);
    }

    [Fact]
    public async Task SearchVehicles_FilterByCategory_ReturnsFilteredResults()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        var response = await httpClient.GetAsync("/api/vehicles?category=Sport", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonSerializer.Deserialize<PagedResult<VehicleDto>>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.NotNull(result);
        Assert.True(result.TotalCount > 0);
        Assert.All(result.Items, v => Assert.Equal("Sport", v.Category));
    }

    [Fact]
    public async Task SearchVehicles_WithCoordinates_PrioritizesNearbyResults()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        var response = await httpClient.GetAsync("/api/vehicles?latitude=37.3382&longitude=-121.8863&radiusKm=120", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonSerializer.Deserialize<PagedResult<VehicleDto>>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.NotNull(result);
        Assert.NotEmpty(result!.Items);
        Assert.All(result.Items, v => Assert.True(v.DistanceKm == null || v.DistanceKm <= 120));
        Assert.DoesNotContain(result.Items, v => v.Location == "Los Angeles, CA");
    }

    [Fact]
    public async Task GetVehicleById_ValidId_ReturnsVehicle()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        var response = await httpClient.GetAsync("/api/vehicles/1", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var vehicle = await response.Content.ReadFromJsonAsync<VehicleDetailDto>(cancellationToken);

        Assert.NotNull(vehicle);
        Assert.Equal(1, vehicle.Id);
        Assert.NotEmpty(vehicle.Make);
        Assert.NotEmpty(vehicle.Model);
    }

    [Fact]
    public async Task GetVehicleById_InvalidId_ReturnsNotFound()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        var response = await httpClient.GetAsync("/api/vehicles/999", cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCategories_ReturnsAllCategories()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        var response = await httpClient.GetAsync("/api/vehicles/categories", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var categories = await response.Content.ReadFromJsonAsync<List<string>>(cancellationToken);

        Assert.NotNull(categories);
        Assert.Contains("Sport", categories);
        Assert.Contains("Cruiser", categories);
        Assert.Contains("Touring", categories);
    }
}

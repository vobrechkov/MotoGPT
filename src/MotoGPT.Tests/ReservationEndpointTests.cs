using System.Net.Http.Json;
using MotoGPT.Vehicles.Api.Features.Reservations.Models;

namespace MotoGPT.Tests;

public class ReservationEndpointTests
{
    [Fact]
    public async Task CreateReservation_ValidRequest_ReturnsCreated()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        var request = new CreateReservationRequest
        {
            VehicleId = 1,
            CustomerName = "John Doe",
            CustomerEmail = "john@example.com",
            CustomerPhone = "+1-555-0100",
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(3)
        };

        var response = await httpClient.PostAsJsonAsync("/api/reservations", request, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var reservation = await response.Content.ReadFromJsonAsync<ReservationDto>(cancellationToken);

        Assert.NotNull(reservation);
        Assert.Equal(1, reservation.VehicleId);
        Assert.Equal("John Doe", reservation.CustomerName);
        Assert.True(reservation.TotalCost > 0);
    }

    [Fact]
    public async Task CreateReservation_InvalidEmail_ReturnsBadRequest()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        var request = new CreateReservationRequest
        {
            VehicleId = 1,
            CustomerName = "John Doe",
            CustomerEmail = "invalid-email",
            CustomerPhone = "+1-555-0100",
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(3)
        };

        var response = await httpClient.PostAsJsonAsync("/api/reservations", request, cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_PastStartDate_ReturnsBadRequest()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        var request = new CreateReservationRequest
        {
            VehicleId = 1,
            CustomerName = "John Doe",
            CustomerEmail = "john@example.com",
            CustomerPhone = "+1-555-0100",
            StartDate = DateTime.Today.AddDays(-1),
            EndDate = DateTime.Today.AddDays(3)
        };

        var response = await httpClient.PostAsJsonAsync("/api/reservations", request, cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetReservationById_ValidId_ReturnsReservation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        // First create a reservation
        var createRequest = new CreateReservationRequest
        {
            VehicleId = 1,
            CustomerName = "John Doe",
            CustomerEmail = "john@example.com",
            CustomerPhone = "+1-555-0100",
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(3)
        };

        var createResponse = await httpClient.PostAsJsonAsync("/api/reservations", createRequest, cancellationToken);
        var createdReservation = await createResponse.Content.ReadFromJsonAsync<ReservationDto>(cancellationToken);

        // Now get it by ID
        var response = await httpClient.GetAsync($"/api/reservations/{createdReservation!.Id}", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reservation = await response.Content.ReadFromJsonAsync<ReservationDto>(cancellationToken);

        Assert.NotNull(reservation);
        Assert.Equal(createdReservation.Id, reservation.Id);
    }

    [Fact]
    public async Task CancelReservation_ValidId_ReturnsOk()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.MotoGPT_AppHost>(cancellationToken);

        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        var httpClient = app.CreateHttpClient("apiservice");
        await app.ResourceNotifications.WaitForResourceHealthyAsync("apiservice", cancellationToken);

        // First create a reservation
        var createRequest = new CreateReservationRequest
        {
            VehicleId = 1,
            CustomerName = "John Doe",
            CustomerEmail = "john@example.com",
            CustomerPhone = "+1-555-0100",
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(3)
        };

        var createResponse = await httpClient.PostAsJsonAsync("/api/reservations", createRequest, cancellationToken);
        var createdReservation = await createResponse.Content.ReadFromJsonAsync<ReservationDto>(cancellationToken);

        // Now cancel it
        var response = await httpClient.PutAsync($"/api/reservations/{createdReservation!.Id}/cancel", null, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var cancelledReservation = await response.Content.ReadFromJsonAsync<ReservationDto>(cancellationToken);

        Assert.NotNull(cancelledReservation);
        Assert.Equal("Cancelled", cancelledReservation.Status);
    }
}

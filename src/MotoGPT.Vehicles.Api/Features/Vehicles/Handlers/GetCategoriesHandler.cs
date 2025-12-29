using MotoGPT.Vehicles.Api.Features.Vehicles.Models;
using MotoGPT.Vehicles.Api.Shared.Abstractions;

namespace MotoGPT.Vehicles.Api.Features.Vehicles.Handlers;

public class GetCategoriesHandler : IHandler<List<string>>
{
    public Task<List<string>> HandleAsync(CancellationToken ct = default)
    {
        var categories = Enum.GetNames<VehicleCategory>().ToList();
        return Task.FromResult(categories);
    }
}

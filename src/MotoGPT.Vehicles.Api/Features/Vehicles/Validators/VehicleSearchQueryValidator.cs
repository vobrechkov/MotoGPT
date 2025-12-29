using FluentValidation;
using MotoGPT.Vehicles.Api.Features.Vehicles.Models;

namespace MotoGPT.Vehicles.Api.Features.Vehicles.Validators;

public class VehicleSearchQueryValidator : AbstractValidator<VehicleSearchQuery>
{
    private const int MaxPageSize = 100;

    public VehicleSearchQueryValidator()
    {
        RuleFor(x => x.Make)
            .MaximumLength(100);

        RuleFor(x => x.Location)
            .MaximumLength(100);

        RuleFor(x => x.MinDailyRate)
            .GreaterThanOrEqualTo(0).When(x => x.MinDailyRate.HasValue);

        RuleFor(x => x.MaxDailyRate)
            .GreaterThanOrEqualTo(0).When(x => x.MaxDailyRate.HasValue);

        RuleFor(x => x.MaxDailyRate)
            .GreaterThanOrEqualTo(x => x.MinDailyRate!.Value)
            .When(x => x.MinDailyRate.HasValue && x.MaxDailyRate.HasValue);

        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90)
            .When(x => x.Latitude.HasValue);

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180)
            .When(x => x.Longitude.HasValue);

        RuleFor(x => x)
            .Must(x => x.Latitude.HasValue == x.Longitude.HasValue)
            .WithMessage("Latitude and longitude must be provided together.");

        RuleFor(x => x.RadiusKm)
            .InclusiveBetween(1, 500)
            .When(x => x.Latitude.HasValue && x.Longitude.HasValue);

        RuleFor(x => x.Page)
            .GreaterThan(0);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, MaxPageSize);
    }
}

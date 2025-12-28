using FluentValidation;
using MotoGPT.Vehicles.Api.Features.Reservations.Models;

namespace MotoGPT.Vehicles.Api.Features.Reservations.Validators;

public class CreateReservationValidator : AbstractValidator<CreateReservationRequest>
{
    public CreateReservationValidator()
    {
        RuleFor(x => x.VehicleId)
            .GreaterThan(0)
            .WithMessage("Vehicle ID must be greater than 0");

        RuleFor(x => x.CustomerName)
            .NotEmpty()
            .MaximumLength(100)
            .WithMessage("Customer name is required and must be less than 100 characters");

        RuleFor(x => x.CustomerEmail)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200)
            .WithMessage("Valid email is required");

        RuleFor(x => x.CustomerPhone)
            .NotEmpty()
            .Matches(@"^\+?[\d\s\-\(\)]+$")
            .WithMessage("Valid phone number is required");

        RuleFor(x => x.StartDate)
            .GreaterThanOrEqualTo(DateTime.Today)
            .WithMessage("Start date must be today or in the future");

        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate)
            .WithMessage("End date must be after start date");
    }
}

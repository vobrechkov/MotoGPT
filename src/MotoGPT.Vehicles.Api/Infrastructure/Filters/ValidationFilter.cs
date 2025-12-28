using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MotoGPT.Vehicles.Api.Infrastructure.Filters;

public class ValidationFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var validator = context.HttpContext.RequestServices
            .GetService<IValidator<T>>();

        if (validator is null)
            return await next(context);

        var entity = context.Arguments
            .OfType<T>()
            .FirstOrDefault();

        if (entity is null)
            return TypedResults.BadRequest("Invalid request");

        var validationResult = await validator.ValidateAsync(entity);

        if (!validationResult.IsValid)
        {
            return TypedResults.ValidationProblem(
                validationResult.ToDictionary());
        }

        return await next(context);
    }
}

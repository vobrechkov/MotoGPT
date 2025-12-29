using Microsoft.AspNetCore.Http.HttpResults;
using FluentResults;
using MotoGPT.Vehicles.Api.Shared.Abstractions;

namespace MotoGPT.Vehicles.Api.Infrastructure.Extensions;

public static class ResultExtensions
{
    /// <summary>
    /// Maps Result<T> to Created, NotFound, or BadRequest
    /// </summary>
    public static Results<Created<T>, NotFound, BadRequest<string>> ToCreatedResult<T>(
        this Result<T> result,
        Func<T, string> locationFactory)
    {
        if (result.IsSuccess)
            return TypedResults.Created(locationFactory(result.Value), result.Value);

        if (result.Errors.Any(e => e is NotFoundError))
            return TypedResults.NotFound();

        var errorMessage = string.Join("; ", result.Errors.Select(e => e.Message));
        return TypedResults.BadRequest(errorMessage);
    }

    /// <summary>
    /// Maps Result<T> to Ok, NotFound, or BadRequest
    /// </summary>
    public static Results<Ok<T>, NotFound, BadRequest<string>> ToOkResult<T>(
        this Result<T> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        if (result.Errors.Any(e => e is NotFoundError))
            return TypedResults.NotFound();

        var errorMessage = string.Join("; ", result.Errors.Select(e => e.Message));
        return TypedResults.BadRequest(errorMessage);
    }
}

namespace MotoGPT.Vehicles.Api.Shared.Abstractions;

/// <summary>
/// Marker interface for handlers with a request and response
/// </summary>
/// <typeparam name="TRequest">The request type</typeparam>
/// <typeparam name="TResponse">The response type</typeparam>
public interface IHandler<in TRequest, TResponse>
{
    /// <summary>
    /// Handles the request asynchronously
    /// </summary>
    /// <param name="request">The request to handle</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>The response</returns>
    Task<TResponse> HandleAsync(TRequest request, CancellationToken ct = default);
}

/// <summary>
/// Marker interface for handlers with only a response (no input)
/// </summary>
/// <typeparam name="TResponse">The response type</typeparam>
public interface IHandler<TResponse>
{
    /// <summary>
    /// Handles the request asynchronously
    /// </summary>
    /// <param name="ct">Cancellation token</param>
    /// <returns>The response</returns>
    Task<TResponse> HandleAsync(CancellationToken ct = default);
}

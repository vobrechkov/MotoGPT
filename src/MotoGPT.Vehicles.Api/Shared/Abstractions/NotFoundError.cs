namespace MotoGPT.Vehicles.Api.Shared.Abstractions;

/// <summary>
/// Represents a not found error in the FluentResults pattern
/// </summary>
public class NotFoundError : FluentResults.Error
{
    public NotFoundError() : base("Resource not found")
    {
    }

    public NotFoundError(string message) : base(message)
    {
    }
}

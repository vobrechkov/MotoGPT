using System.Reflection;
using MotoGPT.Vehicles.Api.Shared.Abstractions;

namespace MotoGPT.Vehicles.Api.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all handlers in the assembly that implement IHandler interfaces
    /// </summary>
    public static IServiceCollection AddHandlers(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        var handlerTypes = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && IsHandler(t))
            .ToList();

        foreach (var handlerType in handlerTypes)
        {
            services.AddScoped(handlerType);
        }

        return services;
    }

    private static bool IsHandler(Type type)
    {
        return type.GetInterfaces()
            .Any(i => i.IsGenericType &&
                     (i.GetGenericTypeDefinition() == typeof(IHandler<,>) ||
                      i.GetGenericTypeDefinition() == typeof(IHandler<>)));
    }
}

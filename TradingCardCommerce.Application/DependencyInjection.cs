using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace TradingCardCommerce.Application;

/// <summary>
/// Extension class for Application layer dependency injection.
/// This centralizes all application layer service registrations.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds application services to the service collection.
    /// This includes MediatR for CQRS and FluentValidation for request validation.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Add MediatR for CQRS pattern
        // MediatR enables the Command Query Responsibility Segregation pattern
        // by routing commands and queries to their respective handlers
        // Commands (IRequest<T>) are handled by IRequestHandler<TCommand, TResponse>
        // Queries (IRequest<T>) are handled by IRequestHandler<TQuery, TResponse>
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));

        // Add FluentValidation for request validation
        // Validators automatically validate commands/queries before they reach handlers
        // This ensures data integrity at the application layer boundary
        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}


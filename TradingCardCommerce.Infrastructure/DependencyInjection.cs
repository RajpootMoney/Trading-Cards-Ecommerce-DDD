using Amazon.SQS;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TradingCardCommerce.Domain.Repositories;
using TradingCardCommerce.Infrastructure.Data;
using TradingCardCommerce.Infrastructure.Messaging;
using TradingCardCommerce.Infrastructure.Repositories;

namespace TradingCardCommerce.Infrastructure;

/// <summary>
/// Extension class for dependency injection configuration.
/// This class centralizes all infrastructure layer service registrations.
/// Following the Dependency Injection pattern, this keeps the Presentation layer
/// clean and allows for easy swapping of implementations.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds infrastructure services to the service collection.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        // Register DbContext
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(
                configuration.GetConnectionString("DefaultConnection")
                    ?? "Data Source=tradingcards.db"
            )
        );

        // Register repositories
        // Repositories are registered as scoped (one per HTTP request)
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITradingCardRepository, TradingCardRepository>();
        services.AddScoped<IListingRepository, ListingRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();

        // Register AWS SQS client for ElasticMQ
        // ElasticMQ is compatible with AWS SQS API
        var elasticMqUrl = configuration["ElasticMQ:ServiceUrl"] ?? "http://localhost:9324";
        services.AddSingleton<IAmazonSQS>(sp =>
        {
            var config = new AmazonSQSConfig
            {
                ServiceURL = elasticMqUrl,
                UseHttp = true // ElasticMQ uses HTTP, not HTTPS
            };
            return new AmazonSQSClient("dummy", "dummy", config); // Dummy credentials for ElasticMQ
        });

        // Register message queue service
        services.AddScoped<IMessageQueueService, ElasticMqService>();

        // Register JWT Token Service
        // This service is registered here but interface is in Application layer
        // Following Dependency Inversion Principle
        services.AddScoped<
            TradingCardCommerce.Application.Services.IJwtTokenService,
            TradingCardCommerce.Infrastructure.Services.JwtTokenService
        >();

        // CACHING: Configure in-memory caching
        // =====================================
        // IMemoryCache is a built-in ASP.NET Core service for in-memory caching
        // It's thread-safe and automatically manages memory pressure
        services.AddMemoryCache(options =>
        {
            // Configure memory cache size limit (optional)
            // Default is unlimited, but we can set a limit to prevent memory issues
            //options.SizeLimit = 1024; // Maximum number of cache entries
        });

        // Register cache service
        // CACHING: Configure cache options from appsettings.json
        var defaultExpiration = int.TryParse(
            configuration["Caching:DefaultExpirationMinutes"],
            out var exp
        )
            ? exp
            : 15;
        var cachingEnabled = bool.TryParse(configuration["Caching:Enabled"], out var enabled)
            ? enabled
            : true;

        services.Configure<Services.CacheOptions>(options =>
        {
            options.DefaultExpirationMinutes = defaultExpiration;
            options.Enabled = cachingEnabled;
        });
        services.AddSingleton<
            TradingCardCommerce.Application.Services.ICacheService,
            Services.CacheService
        >();

        return services;
    }
}

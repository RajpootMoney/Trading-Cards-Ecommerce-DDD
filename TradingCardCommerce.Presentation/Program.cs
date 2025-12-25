using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Versioning;
using Serilog;
using TradingCardCommerce.Application;
using TradingCardCommerce.Infrastructure;
using TradingCardCommerce.Infrastructure.Data;
using TradingCardCommerce.Infrastructure.HealthChecks;
using TradingCardCommerce.Presentation.Authentication;
using TradingCardCommerce.Presentation.Middleware;

// Configure Serilog for structured logging
// Serilog provides structured logging with rich context information
// This is essential for enterprise applications for monitoring, debugging, and auditing
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(
        new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile(
                $"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json",
                optional: true
            )
            .AddEnvironmentVariables()
            .Build()
    )
    .Enrich.FromLogContext()
    .Enrich.WithEnvironmentName()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .WriteTo.Console()
    .WriteTo.File(
        path: "logs/trading-card-commerce-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
    )
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);

// Use Serilog for logging
builder.Host.UseSerilog();

// Add services to the container
// Configure API Versioning
// ========================
// API versioning allows maintaining backward compatibility while evolving the API.
// This enables gradual migration and clear deprecation strategies.
builder.Services.AddControllers(options =>
{
    // Enforce authorization globally unless explicitly allowed
    var policy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(policy));
});

// API Versioning Configuration
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true; // Include API version in response headers
    options.ApiVersionReader = ApiVersionReader.Combine(
        new UrlSegmentApiVersionReader(), // /api/v1/users
        new HeaderApiVersionReader("api-version"), // Header: api-version: 1.0
        new QueryStringApiVersionReader("version") // Query: ?version=1.0
    );
});

// Add API versioning to Swagger
builder.Services.AddVersionedApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // Configure Swagger for API versioning
    c.SwaggerDoc(
        "v1",
        new Microsoft.OpenApi.Models.OpenApiInfo
        {
            Title = "Trading Card Commerce API",
            Version = "v1.0",
            Description =
                "Enterprise-grade e-commerce API for trading cards built with DDD principles",
            Contact = new Microsoft.OpenApi.Models.OpenApiContact
            {
                Name = "Trading Card Commerce",
                Email = "support@tradingcardcommerce.com"
            }
        }
    );

    // Add JWT authentication to Swagger
    c.AddSecurityDefinition(
        "Bearer",
        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Description =
                "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
            Name = "Authorization",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
            Scheme = "Bearer"
        }
    );

    // Add API Key authentication to Swagger
    c.AddSecurityDefinition(
        "ApiKey",
        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Description = "API Key for service-to-service authentication. Enter your API key.",
            Name = "X-API-Key",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey
        }
    );

    c.AddSecurityRequirement(
        new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            },
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id = "ApiKey"
                    }
                },
                Array.Empty<string>()
            }
        }
    );
});

// Configure Production-Ready CORS Policy
// =======================================
// CORS (Cross-Origin Resource Sharing) controls which origins can access the API.
//
// Security Best Practices:
// - Whitelist specific origins (not AllowAnyOrigin)
// - Only allow necessary HTTP methods
// - Only allow required headers
// - Use credentials only when needed
//
// Current Configuration:
// - Reads allowed origins from appsettings.json
// - Allows specific methods and headers
// - Supports credentials for authenticated requests
var corsOrigins =
    builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();
var corsMethods =
    builder.Configuration.GetSection("Cors:AllowedMethods").Get<string[]>()
    ?? new[] { "GET", "POST", "PUT", "DELETE" };
var corsHeaders =
    builder.Configuration.GetSection("Cors:AllowedHeaders").Get<string[]>()
    ?? new[] { "Content-Type", "Authorization" };
var allowCredentials = builder.Configuration.GetValue<bool>("Cors:AllowCredentials", false);

builder.Services.AddCors(options =>
{
    // Production CORS policy - whitelist specific origins
    options.AddPolicy(
        "Production",
        policy =>
        {
            if (corsOrigins.Length > 0)
            {
                policy.WithOrigins(corsOrigins).WithMethods(corsMethods).WithHeaders(corsHeaders);

                if (allowCredentials)
                {
                    policy.AllowCredentials();
                }
            }
            else
            {
                // Fallback for development if no origins configured
                policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
            }
        }
    );

    // Development policy - more permissive (only for development)
    options.AddPolicy(
        "Development",
        policy =>
        {
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
        }
    );
});

// Add Infrastructure services (DbContext, Repositories, Message Queue)
builder.Services.AddInfrastructure(builder.Configuration);

// Add Application services (MediatR for CQRS, FluentValidation)
// CQRS (Command Query Responsibility Segregation) separates read and write operations
// Commands change state, Queries read state - this improves scalability and maintainability
builder.Services.AddApplication();

// Configure Rate Limiting
// =======================
// Rate limiting prevents API abuse and protects against DDoS attacks.
//
// How It Works:
// - Limits requests per time window (e.g., 100 requests per minute)
// - Different limits for authenticated vs anonymous users
// - Returns 429 (Too Many Requests) when limit exceeded
//
// Benefits:
// - Prevents brute force attacks
// - Protects against DDoS
// - Ensures fair resource usage
// - Prevents cost overruns
var rateLimitingEnabled = builder.Configuration.GetValue<bool>(
    "RateLimiting:EnableRateLimiting",
    true
);
var permitLimit = builder.Configuration.GetValue<int>("RateLimiting:PermitLimit", 100);

//var windowMinutes = builder.Configuration.GetValue<int>("RateLimiting:Window", 1);
var window = builder.Configuration.GetValue<TimeSpan>("RateLimiting:Window");
var windowMinutes = window.TotalMinutes;
var anonymousPermitLimit = builder.Configuration.GetValue<int>(
    "RateLimiting:AnonymousPermitLimit",
    10
);

//var anonymousWindowMinutes = builder.Configuration.GetValue<int>("RateLimiting:AnonymousWindow", 1);
var anonymousWindow = builder.Configuration.GetValue<TimeSpan>("RateLimiting:AnonymousWindow");
var anonymousWindowMinutes = window.TotalMinutes;

if (rateLimitingEnabled)
{
    builder.Services.AddRateLimiter(options =>
    {
        // Global rate limiter for authenticated users
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        {
            var isAuthenticated = httpContext.User?.Identity?.IsAuthenticated ?? false;

            if (isAuthenticated)
            {
                // Authenticated users get higher limit
                var partitionKey =
                    httpContext.User?.Identity?.Name
                    ?? httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = TimeSpan.FromMinutes(windowMinutes),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = builder.Configuration.GetValue<int>(
                            "RateLimiting:QueueLimit",
                            0
                        )
                    }
                );
            }
            else
            {
                // Anonymous users get lower limit
                var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = anonymousPermitLimit,
                        Window = TimeSpan.FromMinutes(anonymousWindowMinutes),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }
                );
            }
        });

        // Rejection response
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, token) =>
        {
            context.HttpContext.Response.Headers.Append(
                "Retry-After",
                ((int)TimeSpan.FromMinutes(windowMinutes).TotalSeconds).ToString()
            );
            await context.HttpContext.Response.WriteAsync(
                "Rate limit exceeded. Please try again later.",
                token
            );
        };
    });
}

// Configure Request Throttling
// =============================
// Request throttling limits concurrent requests per client.
// This complements rate limiting by controlling simultaneous connections.
var maxConcurrentRequests = builder.Configuration.GetValue<int>(
    "RequestThrottling:MaxConcurrentRequests",
    10
);
var retryAfterSeconds = builder.Configuration.GetValue<int>(
    "RequestThrottling:RetryAfterSeconds",
    60
);

builder.Services.AddSingleton(
    new RequestThrottlingOptions
    {
        MaxConcurrentRequests = maxConcurrentRequests,
        RetryAfterSeconds = retryAfterSeconds
    }
);

// Configure IP Filtering
// ======================
// IP filtering allows whitelisting or blacklisting IP addresses.
// Useful for admin endpoints or blocking known malicious IPs.
var ipWhitelistEnabled = builder.Configuration.GetValue<bool>(
    "IpFiltering:WhitelistEnabled",
    false
);
var ipBlacklistEnabled = builder.Configuration.GetValue<bool>(
    "IpFiltering:BlacklistEnabled",
    false
);
var ipWhitelist =
    builder.Configuration.GetSection("IpFiltering:Whitelist").Get<List<string>>()
    ?? new List<string>();
var ipBlacklist =
    builder.Configuration.GetSection("IpFiltering:Blacklist").Get<List<string>>()
    ?? new List<string>();

builder.Services.AddSingleton(
    new IpFilterOptions
    {
        WhitelistEnabled = ipWhitelistEnabled,
        Whitelist = ipWhitelist,
        BlacklistEnabled = ipBlacklistEnabled,
        Blacklist = ipBlacklist
    }
);

// Configure Authentication (JWT Bearer + API Key)
// =================================================
//
// JWT (JSON Web Token) Authentication:
// ====================================
// JWT is a stateless authentication mechanism for user authentication.
//
// How It Works:
// 1. User logs in with credentials
// 2. Server validates and generates JWT token
// 3. Client stores token and sends it in Authorization header
// 4. Server validates token on each request
//
// Benefits:
// - Stateless: No server-side session storage
// - Scalable: Works across multiple servers
// - Secure: Signed with secret key
//
// API Key Authentication:
// ======================
// API Key authentication for service-to-service communication.
// Allows services to authenticate without user context.
//
// Configuration:
// - SecretKey: Used to sign JWT tokens (MUST be strong in production!)
// - Issuer: Who issued the JWT token
// - Audience: Who the JWT token is intended for
// - Expiration: How long JWT token is valid (default 1 hour)
var jwtSecretKey =
    builder.Configuration["Jwt:SecretKey"]
    ?? throw new InvalidOperationException("JWT SecretKey is not configured");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "TradingCardCommerce";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "TradingCardCommerce";

builder
    .Services.AddAuthentication(options =>
    {
        // Set default authentication scheme to JWT Bearer
        // This means JWT Bearer is used by default, but API Key can also be used
        options.DefaultAuthenticateScheme = Microsoft
            .AspNetCore
            .Authentication
            .JwtBearer
            .JwtBearerDefaults
            .AuthenticationScheme;
        options.DefaultChallengeScheme = Microsoft
            .AspNetCore
            .Authentication
            .JwtBearer
            .JwtBearerDefaults
            .AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        // Configure JWT token validation
        options.TokenValidationParameters =
            new Microsoft.IdentityModel.Tokens.TokenValidationParameters
            {
                ValidateIssuerSigningKey = true, // Verify token signature
                IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                    System.Text.Encoding.UTF8.GetBytes(jwtSecretKey)
                ),

                ValidateIssuer = true, // Verify token issuer
                ValidIssuer = jwtIssuer,

                ValidateAudience = true, // Verify token audience
                ValidAudience = jwtAudience,

                ValidateLifetime = true, // Check if token is expired
                ClockSkew = TimeSpan.Zero // No tolerance for expiration time
            };
    })
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>("ApiKey", options => { });

// Configure Authorization Policies
// =================================
// Policy-Based Authorization allows fine-grained access control.
//
// RBAC (Role-Based Access Control):
// - Users have roles (Buyer, Seller, Admin)
// - Policies check if user has required role
// - More flexible than simple role checks
//
// Why Use Policies?
// - Reusable: Define once, use everywhere
// - Flexible: Can combine multiple requirements
// - Testable: Easy to test authorization logic
// - Maintainable: Centralized authorization rules
builder.Services.AddAuthorization(options =>
{
    // Policy: Only Admin users can access
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

    // Policy: Sellers and Admins can access
    options.AddPolicy("SellerOrAdmin", policy => policy.RequireRole("Seller", "Admin"));

    // Policy: Authenticated users (any role)
    options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser());

    // Policy: Can manage listings (Seller or Admin)
    options.AddPolicy("CanManageListings", policy => policy.RequireRole("Seller", "Admin"));

    // Policy: Can manage orders (Buyer, Seller, or Admin)
    options.AddPolicy("CanManageOrders", policy => policy.RequireRole("Buyer", "Seller", "Admin"));

    // Policy: API Key or JWT authentication
    options.AddPolicy(
        "ApiKeyOrJwt",
        policy =>
            policy
                .AddAuthenticationSchemes(
                    "ApiKey",
                    Microsoft
                        .AspNetCore
                        .Authentication
                        .JwtBearer
                        .JwtBearerDefaults
                        .AuthenticationScheme
                )
                .RequireAuthenticatedUser()
    );
});

// Add Health Checks
// Health checks are essential for monitoring application health in production
// They help identify issues before they affect users
builder
    .Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready", "liveness" });

var app = builder.Build();

// Initialize database with seed data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogInformation("Initializing database with seed data...");
        await DbInitializer.InitializeAsync(context);
        logger.LogInformation("Database initialization completed successfully.");
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
        throw;
    }
}

// Configure the HTTP request pipeline
// ===================================
// Middleware order is critical! Process in this order:
// 1. Security headers (first - protect all responses)
// 2. IP filtering (early - block before processing)
// 3. Request throttling (early - limit concurrent requests)
// 4. Request logging (log all requests)
// 5. Rate limiting (limit requests per time window)
// 6. Exception handling (catch errors)
// 7. CORS (handle cross-origin requests)
// 8. Authentication & Authorization (validate users)

// 1. Security Headers Middleware - Add security headers to all responses
app.UseMiddleware<SecurityHeadersMiddleware>();

// 2. IP Filtering Middleware - Whitelist/Blacklist IP addresses
app.UseMiddleware<IpFilterMiddleware>();

// 3. Request Throttling Middleware - Limit concurrent requests per IP
app.UseMiddleware<RequestThrottlingMiddleware>();

// 4. Request logging middleware - logs all incoming requests
// This should be early in the pipeline to capture all requests
app.UseMiddleware<RequestLoggingMiddleware>();

// 4.5. Response Caching - Add HTTP cache headers for GET requests
// ================================================================
// CACHING BEST PRACTICE: HTTP Response Caching
// This middleware adds Cache-Control, ETag, and Last-Modified headers
// to enable browser/CDN/proxy caching of GET responses.
// Only applies to public GET requests (not authenticated endpoints).
app.UseMiddleware<ResponseCachingMiddleware>();

// 5. Rate Limiting - Limit requests per time window
if (rateLimitingEnabled)
{
    app.UseRateLimiter();
}

// 6. Global exception handler - catches all unhandled exceptions
// This ensures consistent error responses and prevents sensitive information leakage
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Trading Card Commerce API v1.0");
    });
}

app.UseHttpsRedirection();

// 7. CORS - Handle cross-origin requests
// Use production policy if origins are configured, otherwise use development policy
var corsPolicy = corsOrigins.Length > 0 ? "Production" : "Development";
app.UseCors(corsPolicy);

// Authentication & Authorization Middleware
// =========================================
// Order is important! Authentication must come before Authorization.
//
// Authentication: "Who are you?" - Validates JWT token
// Authorization: "What can you do?" - Checks permissions/roles
app.UseAuthentication(); // Validates JWT tokens
app.UseAuthorization(); // Checks if user has required permissions

// Map health check endpoints
// /health/ready - checks if the application is ready to accept traffic
// /health/live - checks if the application is alive
app.MapHealthChecks(
    "/health/ready",
    new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    }
);

app.MapHealthChecks(
    "/health/live",
    new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("liveness")
    }
);

app.MapControllers();

// Ensure any buffered events are sent at shutdown
app.Lifetime.ApplicationStopped.Register(Log.CloseAndFlush);

try
{
    Log.Information("Starting Trading Card Commerce API");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

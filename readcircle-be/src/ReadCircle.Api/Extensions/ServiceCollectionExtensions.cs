using Microsoft.EntityFrameworkCore;
using ReadCircle.Infrastructure.Data;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Repositories;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Infrastructure.Services;
using ReadCircle.Core.Interfaces.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using StackExchange.Redis;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using ReadCircle.Core.Common;
using ReadCircle.Api.Filters;
using ReadCircle.Infrastructure.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ReadCircle.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure JwtSettings so we can use it with dependency injection
        services.Configure<JwtSettings>(configuration.GetSection("JwtSettings"));
        
        // JWT Authentication
        var jwtSettingsSection = configuration.GetSection("JwtSettings");
        var jwtSettings = new JwtSettings();
        jwtSettingsSection.Bind(jwtSettings);

        if (string.IsNullOrEmpty(jwtSettings.SecretKey))
        {
            throw new InvalidOperationException("JWT Secret Key is not configured");
        }
        
        var key = Encoding.ASCII.GetBytes(jwtSettings.SecretKey);
        
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false; // Set to true in production
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });
        
        services.AddAuthorization();
        
        // Validation filters
        services.AddScoped<ValidationActionFilter>();
        
        return services;
    }

    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<ReadCircleDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        // JWT Settings
        services.Configure<JwtSettings>(configuration.GetSection("JwtSettings"));
        
        // Redis Configuration
        services.Configure<RedisCacheSettings>(configuration.GetSection("Redis"));
        
        // OpenAI Configuration (Task 009)
        services.Configure<OpenAISettings>(configuration.GetSection("OpenAI"));
        
        // Redis Connection
        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(configuration.GetSection("Redis")?["ConnectionString"] ?? "localhost:6379"));
        
        // Redis Cache (StackExchange)
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetSection("Redis")?["ConnectionString"] ?? "localhost:6379";
        });
        
        // Cache Service (use existing CacheService)
        services.AddScoped<ICacheService, CacheService>();
        
        // Authentication Services - Use fully qualified names to avoid ambiguity
        services.AddScoped<ReadCircle.Core.Interfaces.Services.ITokenService, TokenService>();
        services.AddScoped<ReadCircle.Core.Interfaces.Services.IAuthService, AuthService>();

        // Repositories first (no dependencies on other services)
        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRecommendationRepository, RecommendationRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Infrastructure services (basic dependencies)
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IOpenAIService, OpenAIService>();
        
        // Core business services (depend on repositories and infrastructure)
        services.AddScoped<BookService>();
        services.AddScoped<UserService>();
        services.AddScoped<ReviewService>();
        services.AddScoped<BookSeedingService>();
        
        // LLM Service (depends on OpenAI service and repositories)
        services.AddScoped<LLMRecommendationService>();
        
        // Recommendation Service (depends on LLM service)
        services.AddScoped<RecommendationService>();
        
        // Cached Services (decorators - depend on base services)
        services.AddScoped<ReadCircle.Core.Interfaces.Services.IBookService>(provider =>
        {
            var originalService = provider.GetRequiredService<BookService>();
            var cacheService = provider.GetRequiredService<ICacheService>();
            return new CachedBookService(originalService, cacheService);
        });

        services.AddScoped<ReadCircle.Core.Interfaces.Services.IReviewService>(provider =>
        {
            var originalService = provider.GetRequiredService<ReviewService>();
            var cacheService = provider.GetRequiredService<ICacheService>();
            return new CachedReviewService(originalService, cacheService);
        });

        services.AddScoped<ReadCircle.Core.Interfaces.Services.IUserService>(provider =>
        {
            var originalService = provider.GetRequiredService<UserService>();
            var cacheService = provider.GetRequiredService<ICacheService>();
            return new CachedUserService(originalService, cacheService);
        });

        services.AddScoped<ReadCircle.Core.Interfaces.Services.IRecommendationService>(provider =>
        {
            var originalService = provider.GetRequiredService<RecommendationService>();
            var cacheService = provider.GetRequiredService<ICacheService>();
            return new CachedRecommendationService(originalService, cacheService);
        });

        // Background Services
        services.AddHostedService<RatingAggregationService>();
        services.AddHostedService<CacheWarmupService>();
        services.AddHostedService<RecommendationGenerationService>();
        services.AddHostedService<OpenAIBudgetMonitorService>();

        // Health checks
        services.AddHealthChecks()
            .AddNpgSql(configuration.GetConnectionString("DefaultConnection")!, name: "postgresql")
            .AddRedis(configuration.GetSection("Redis:ConnectionString").Value!, name: "redis")
            .AddCheck<OpenAIHealthCheck>("openai", HealthStatus.Degraded);

        return services;
    }
}
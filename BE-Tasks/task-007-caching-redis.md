# Task 007: Caching Implementation with Redis

## Objective
Implement Redis caching for improved performance, including book searches, user recommendations, and frequently accessed data.

## Prerequisites
- Task 006 completed
- Redis server available and configured
- All core functionality working

## Tasks

### 7.1 Create Cache Service Interface and Implementation

#### ReadCircle.Core/Interfaces/Infrastructure/ICacheService.cs
```csharp
namespace ReadCircle.Core.Interfaces.Infrastructure;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key) where T : class;
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) where T : class;
    Task RemoveAsync(string key);
    Task RemoveByPatternAsync(string pattern);
    Task<bool> ExistsAsync(string key);
    Task ClearAllAsync();
    Task SetStringAsync(string key, string value, TimeSpan? expiration = null);
    Task<string?> GetStringAsync(string key);
}
```

### 7.2 Create Redis Cache Service Implementation

#### ReadCircle.Infrastructure/Services/RedisCacheService.cs
```csharp
using Microsoft.Extensions.Options;
using ReadCircle.Core.Interfaces.Infrastructure;
using StackExchange.Redis;
using System.Text.Json;

namespace ReadCircle.Infrastructure.Services;

public class RedisCacheService : ICacheService
{
    private readonly IDatabase _database;
    private readonly RedisCacheSettings _settings;
    private readonly IConnectionMultiplexer _connectionMultiplexer;
    
    public RedisCacheService(IConnectionMultiplexer connectionMultiplexer, IOptions<RedisCacheSettings> settings)
    {
        _connectionMultiplexer = connectionMultiplexer;
        _settings = settings.Value;
        _database = _connectionMultiplexer.GetDatabase(_settings.Database);
    }
    
    public async Task<T?> GetAsync<T>(string key) where T : class
    {
        var cacheKey = GetCacheKey(key);
        var value = await _database.StringGetAsync(cacheKey);
        
        if (!value.HasValue)
        {
            return null;
        }
        
        return JsonSerializer.Deserialize<T>(value!);
    }
    
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) where T : class
    {
        var cacheKey = GetCacheKey(key);
        var serializedValue = JsonSerializer.Serialize(value);
        var expirationTime = expiration ?? TimeSpan.Parse(_settings.DefaultExpiration);
        
        await _database.StringSetAsync(cacheKey, serializedValue, expirationTime);
    }
    
    public async Task RemoveAsync(string key)
    {
        var cacheKey = GetCacheKey(key);
        await _database.KeyDeleteAsync(cacheKey);
    }
    
    public async Task RemoveByPatternAsync(string pattern)
    {
        var server = _connectionMultiplexer.GetServer(_connectionMultiplexer.GetEndPoints().First());
        var keys = server.Keys(pattern: GetCacheKey(pattern));
        
        if (keys.Any())
        {
            await _database.KeyDeleteAsync(keys.ToArray());
        }
    }
    
    public async Task<bool> ExistsAsync(string key)
    {
        var cacheKey = GetCacheKey(key);
        return await _database.KeyExistsAsync(cacheKey);
    }
    
    public async Task ClearAllAsync()
    {
        var server = _connectionMultiplexer.GetServer(_connectionMultiplexer.GetEndPoints().First());
        await server.FlushDatabaseAsync(_settings.Database);
    }
    
    public async Task SetStringAsync(string key, string value, TimeSpan? expiration = null)
    {
        var cacheKey = GetCacheKey(key);
        var expirationTime = expiration ?? TimeSpan.Parse(_settings.DefaultExpiration);
        
        await _database.StringSetAsync(cacheKey, value, expirationTime);
    }
    
    public async Task<string?> GetStringAsync(string key)
    {
        var cacheKey = GetCacheKey(key);
        return await _database.StringGetAsync(cacheKey);
    }
    
    private string GetCacheKey(string key)
    {
        return $"{_settings.KeyPrefix}{key}";
    }
}
```

### 7.3 Create Cache Configuration

#### ReadCircle.Core/Common/RedisCacheSettings.cs
```csharp
namespace ReadCircle.Core.Common;

public class RedisCacheSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public int Database { get; set; } = 0;
    public string KeyPrefix { get; set; } = "readcircle:";
    public string DefaultExpiration { get; set; } = "01:00:00";
}
```

### 7.4 Create Cache Key Constants

#### ReadCircle.Core/Common/CacheKeys.cs
```csharp
namespace ReadCircle.Core.Common;

public static class CacheKeys
{
    // Books
    public const string BookDetails = "book:details:{0}";
    public const string BookSearch = "book:search:{0}:{1}:{2}"; // query:page:filters
    public const string BookGenres = "book:genres";
    public const string TopRatedBooks = "book:top-rated:{0}";
    
    // User
    public const string UserProfile = "user:profile:{0}";
    public const string UserStats = "user:stats:{0}";
    public const string UserFavorites = "user:favorites:{0}:{1}:{2}"; // userId:page:filters
    public const string UserReviews = "user:reviews:{0}";
    
    // Reviews
    public const string BookReviews = "book:reviews:{0}:{1}"; // bookId:page
    public const string ReviewDetails = "review:details:{0}";
    
    // Recommendations
    public const string UserRecommendations = "user:recommendations:{0}:{1}"; // userId:type
    public const string TopRecommendations = "recommendations:top:{0}";
    
    // System
    public const string SystemStats = "system:stats";
    
    // Cache expiration times
    public static class Expiration
    {
        public static readonly TimeSpan Short = TimeSpan.FromMinutes(5);
        public static readonly TimeSpan Medium = TimeSpan.FromMinutes(30);
        public static readonly TimeSpan Long = TimeSpan.FromHours(2);
        public static readonly TimeSpan VeryLong = TimeSpan.FromHours(24);
    }
}
```

### 7.5 Create Cached Book Service Decorator

#### ReadCircle.Infrastructure/Services/CachedBookService.cs
```csharp
using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Core.Interfaces.Services;
using System.Text.Json;

namespace ReadCircle.Infrastructure.Services;

public class CachedBookService : IBookService
{
    private readonly IBookService _bookService;
    private readonly ICacheService _cacheService;
    
    public CachedBookService(IBookService bookService, ICacheService cacheService)
    {
        _bookService = bookService;
        _cacheService = cacheService;
    }
    
    public async Task<PaginatedResponse<BookDto>> GetBooksAsync(BookSearchRequest request)
    {
        var cacheKey = string.Format(CacheKeys.BookSearch, 
            GenerateSearchHash(request.Search), 
            request.Page, 
            GenerateFiltersHash(request));
        
        var cached = await _cacheService.GetAsync<PaginatedResponse<BookDto>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _bookService.GetBooksAsync(request);
        
        if (result.Success && result.Data?.Any() == true)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Short);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<BookDetailDto>> GetBookByIdAsync(Guid bookId, Guid? userId = null)
    {
        // Only cache book details without user-specific data
        var cacheKey = string.Format(CacheKeys.BookDetails, bookId);
        ApiResponse<BookDetailDto>? cached = null;
        
        if (userId == null)
        {
            cached = await _cacheService.GetAsync<ApiResponse<BookDetailDto>>(cacheKey);
            if (cached != null)
            {
                return cached;
            }
        }
        
        var result = await _bookService.GetBookByIdAsync(bookId, userId);
        
        if (result.Success && userId == null)
        {
            // Only cache non-user-specific book details
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Medium);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<List<string>>> GetGenresAsync()
    {
        var cached = await _cacheService.GetAsync<ApiResponse<List<string>>>(CacheKeys.BookGenres);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _bookService.GetGenresAsync();
        
        if (result.Success)
        {
            await _cacheService.SetAsync(CacheKeys.BookGenres, result, CacheKeys.Expiration.VeryLong);
        }
        
        return result;
    }
    
    private static string GenerateSearchHash(string? search)
    {
        return string.IsNullOrEmpty(search) ? "all" : search.GetHashCode().ToString();
    }
    
    private static string GenerateFiltersHash(BookSearchRequest request)
    {
        var filters = new
        {
            request.Genres,
            request.SortBy,
            request.SortDirection,
            request.MinRating,
            request.MinYear,
            request.MaxYear
        };
        
        return JsonSerializer.Serialize(filters).GetHashCode().ToString();
    }
}
```

### 7.6 Create Cached User Service Decorator

#### ReadCircle.Infrastructure/Services/CachedUserService.cs
```csharp
using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Favorites;
using ReadCircle.Core.DTOs.Users;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class CachedUserService : IUserService
{
    private readonly IUserService _userService;
    private readonly ICacheService _cacheService;
    
    public CachedUserService(IUserService userService, ICacheService cacheService)
    {
        _userService = userService;
        _cacheService = cacheService;
    }
    
    public async Task<ApiResponse<UserProfileDto>> GetUserProfileAsync(Guid userId)
    {
        var cacheKey = string.Format(CacheKeys.UserProfile, userId);
        
        var cached = await _cacheService.GetAsync<ApiResponse<UserProfileDto>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _userService.GetUserProfileAsync(userId);
        
        if (result.Success)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Medium);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<UserProfileDto>> UpdateUserProfileAsync(Guid userId, UpdateProfileRequest request)
    {
        var result = await _userService.UpdateUserProfileAsync(userId, request);
        
        if (result.Success)
        {
            // Invalidate user cache
            await InvalidateUserCache(userId);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<object>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        return await _userService.ChangePasswordAsync(userId, request);
    }
    
    public async Task<PaginatedResponse<FavoriteBookDto>> GetUserFavoritesAsync(Guid userId, FavoritesRequest request)
    {
        var cacheKey = string.Format(CacheKeys.UserFavorites, userId, request.Page, GenerateFavoritesHash(request));
        
        var cached = await _cacheService.GetAsync<PaginatedResponse<FavoriteBookDto>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _userService.GetUserFavoritesAsync(userId, request);
        
        if (result.Success)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Medium);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<object>> AddToFavoritesAsync(Guid userId, Guid bookId)
    {
        var result = await _userService.AddToFavoritesAsync(userId, bookId);
        
        if (result.Success)
        {
            await InvalidateUserCache(userId);
            await InvalidateBookCache(bookId);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<object>> RemoveFromFavoritesAsync(Guid userId, Guid bookId)
    {
        var result = await _userService.RemoveFromFavoritesAsync(userId, bookId);
        
        if (result.Success)
        {
            await InvalidateUserCache(userId);
            await InvalidateBookCache(bookId);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<bool>> IsBookFavoriteAsync(Guid userId, Guid bookId)
    {
        // Don't cache this as it's user-specific and changes frequently
        return await _userService.IsBookFavoriteAsync(userId, bookId);
    }
    
    private async Task InvalidateUserCache(Guid userId)
    {
        await _cacheService.RemoveByPatternAsync($"user:*:{userId}*");
    }
    
    private async Task InvalidateBookCache(Guid bookId)
    {
        await _cacheService.RemoveByPatternAsync($"book:*:{bookId}*");
    }
    
    private static string GenerateFavoritesHash(FavoritesRequest request)
    {
        var filters = new
        {
            request.Genres,
            request.SortBy,
            request.SortDirection
        };
        
        return System.Text.Json.JsonSerializer.Serialize(filters).GetHashCode().ToString();
    }
}
```

### 7.7 Create Cached Review Service Decorator

#### ReadCircle.Infrastructure/Services/CachedReviewService.cs
```csharp
using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class CachedReviewService : IReviewService
{
    private readonly IReviewService _reviewService;
    private readonly ICacheService _cacheService;
    
    public CachedReviewService(IReviewService reviewService, ICacheService cacheService)
    {
        _reviewService = reviewService;
        _cacheService = cacheService;
    }
    
    public async Task<PaginatedResponse<ReviewDto>> GetReviewsAsync(ReviewSearchRequest request)
    {
        // Cache book-specific reviews
        if (request.BookId.HasValue && request.UserId == null)
        {
            var cacheKey = string.Format(CacheKeys.BookReviews, request.BookId.Value, request.Page);
            
            var cached = await _cacheService.GetAsync<PaginatedResponse<ReviewDto>>(cacheKey);
            if (cached != null)
            {
                return cached;
            }
            
            var result = await _reviewService.GetReviewsAsync(request);
            
            if (result.Success)
            {
                await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Medium);
            }
            
            return result;
        }
        
        return await _reviewService.GetReviewsAsync(request);
    }
    
    public async Task<ApiResponse<ReviewDto>> GetReviewByIdAsync(Guid reviewId)
    {
        var cacheKey = string.Format(CacheKeys.ReviewDetails, reviewId);
        
        var cached = await _cacheService.GetAsync<ApiResponse<ReviewDto>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _reviewService.GetReviewByIdAsync(reviewId);
        
        if (result.Success)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Long);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<ReviewDto>> CreateReviewAsync(CreateReviewRequest request, Guid userId)
    {
        var result = await _reviewService.CreateReviewAsync(request, userId);
        
        if (result.Success)
        {
            await InvalidateReviewCaches(request.BookId, userId);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<ReviewDto>> UpdateReviewAsync(Guid reviewId, UpdateReviewRequest request, Guid userId)
    {
        var result = await _reviewService.UpdateReviewAsync(reviewId, request, userId);
        
        if (result.Success)
        {
            await _cacheService.RemoveAsync(string.Format(CacheKeys.ReviewDetails, reviewId));
            
            // Get the review to find the book ID for cache invalidation
            var review = await _reviewService.GetReviewByIdAsync(reviewId);
            if (review.Success)
            {
                await InvalidateReviewCaches(review.Data!.BookId, userId);
            }
        }
        
        return result;
    }
    
    public async Task<ApiResponse<object>> DeleteReviewAsync(Guid reviewId, Guid userId)
    {
        // Get the review to find the book ID before deletion
        var review = await _reviewService.GetReviewByIdAsync(reviewId);
        
        var result = await _reviewService.DeleteReviewAsync(reviewId, userId);
        
        if (result.Success && review.Success)
        {
            await _cacheService.RemoveAsync(string.Format(CacheKeys.ReviewDetails, reviewId));
            await InvalidateReviewCaches(review.Data!.BookId, userId);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<List<ReviewDto>>> GetUserReviewsAsync(Guid userId)
    {
        var cacheKey = string.Format(CacheKeys.UserReviews, userId);
        
        var cached = await _cacheService.GetAsync<ApiResponse<List<ReviewDto>>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _reviewService.GetUserReviewsAsync(userId);
        
        if (result.Success)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Medium);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<ReviewDto>> GetUserReviewForBookAsync(Guid userId, Guid bookId)
    {
        // Don't cache user-specific data that changes frequently
        return await _reviewService.GetUserReviewForBookAsync(userId, bookId);
    }
    
    private async Task InvalidateReviewCaches(Guid bookId, Guid userId)
    {
        // Invalidate book reviews cache
        await _cacheService.RemoveByPatternAsync($"book:reviews:{bookId}:*");
        
        // Invalidate user reviews cache
        await _cacheService.RemoveAsync(string.Format(CacheKeys.UserReviews, userId));
        
        // Invalidate book details cache (for updated ratings)
        await _cacheService.RemoveAsync(string.Format(CacheKeys.BookDetails, bookId));
        
        // Invalidate user stats
        await _cacheService.RemoveAsync(string.Format(CacheKeys.UserStats, userId));
        
        // Invalidate book search caches that might include this book
        await _cacheService.RemoveByPatternAsync("book:search:*");
    }
}
```

### 7.8 Create Cache Warming Service

#### ReadCircle.Infrastructure/Services/CacheWarmupService.cs
```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class CacheWarmupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CacheWarmupService> _logger;
    
    public CacheWarmupService(IServiceProvider serviceProvider, ILogger<CacheWarmupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait for application to start
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await WarmupCache();
                await Task.Delay(TimeSpan.FromHours(6), stoppingToken); // Warm up every 6 hours
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during cache warmup");
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }
    }
    
    private async Task WarmupCache()
    {
        using var scope = _serviceProvider.CreateScope();
        var bookService = scope.ServiceProvider.GetRequiredService<IBookService>();
        var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();
        
        _logger.LogInformation("Starting cache warmup");
        
        try
        {
            // Warm up genres
            await bookService.GetGenresAsync();
            
            // Warm up popular book searches
            var popularSearches = new[]
            {
                new BookSearchRequest { SortBy = BookSortBy.Rating, SortDirection = SortDirection.Descending },
                new BookSearchRequest { SortBy = BookSortBy.ReviewCount, SortDirection = SortDirection.Descending },
                new BookSearchRequest { SortBy = BookSortBy.Year, SortDirection = SortDirection.Descending }
            };
            
            foreach (var search in popularSearches)
            {
                await bookService.GetBooksAsync(search);
                await Task.Delay(100, CancellationToken.None); // Small delay between requests
            }
            
            _logger.LogInformation("Cache warmup completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during cache warmup");
        }
    }
}
```

### 7.9 Create Cache Management Controller

#### ReadCircle.Api/Controllers/CacheController.cs
```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Interfaces.Infrastructure;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize] // Consider adding role-based authorization for admin only
public class CacheController : ControllerBase
{
    private readonly ICacheService _cacheService;
    
    public CacheController(ICacheService cacheService)
    {
        _cacheService = cacheService;
    }
    
    /// <summary>
    /// Clear all cache (Admin only)
    /// </summary>
    [HttpDelete("clear-all")]
    public async Task<IActionResult> ClearAllCache()
    {
        await _cacheService.ClearAllAsync();
        
        var response = ApiResponse<object>.SuccessResult(null, "All cache cleared successfully");
        return Ok(response);
    }
    
    /// <summary>
    /// Clear cache by pattern (Admin only)
    /// </summary>
    [HttpDelete("clear/{pattern}")]
    public async Task<IActionResult> ClearCacheByPattern(string pattern)
    {
        await _cacheService.RemoveByPatternAsync(pattern);
        
        var response = ApiResponse<object>.SuccessResult(null, $"Cache cleared for pattern: {pattern}");
        return Ok(response);
    }
    
    /// <summary>
    /// Check if cache key exists
    /// </summary>
    [HttpGet("exists/{key}")]
    public async Task<IActionResult> CacheExists(string key)
    {
        var exists = await _cacheService.ExistsAsync(key);
        
        var response = ApiResponse<bool>.SuccessResult(exists, $"Cache key existence checked: {key}");
        return Ok(response);
    }
}
```

### 7.10 Register Cache Services

#### Update ReadCircle.Api/Extensions/ServiceCollectionExtensions.cs
```csharp
using ReadCircle.Core.Common;
using ReadCircle.Infrastructure.Services;
using StackExchange.Redis;

public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
{
    // ... existing code ...
    
    // Redis Configuration
    services.Configure<RedisCacheSettings>(configuration.GetSection("Redis"));
    
    // Redis Connection
    services.AddSingleton<IConnectionMultiplexer>(sp =>
    {
        var settings = sp.GetRequiredService<IOptions<RedisCacheSettings>>().Value;
        return ConnectionMultiplexer.Connect(settings.ConnectionString);
    });
    
    // Cache Service
    services.AddScoped<ICacheService, RedisCacheService>();
    
    // Original Services
    services.AddScoped<BookService>();
    services.AddScoped<UserService>();
    services.AddScoped<ReviewService>();
    
    // Cached Decorators
    services.AddScoped<IBookService>(provider =>
    {
        var originalService = provider.GetRequiredService<BookService>();
        var cacheService = provider.GetRequiredService<ICacheService>();
        return new CachedBookService(originalService, cacheService);
    });
    
    services.AddScoped<IUserService>(provider =>
    {
        var originalService = provider.GetRequiredService<UserService>();
        var cacheService = provider.GetRequiredService<ICacheService>();
        return new CachedUserService(originalService, cacheService);
    });
    
    services.AddScoped<IReviewService>(provider =>
    {
        var originalService = provider.GetRequiredService<ReviewService>();
        var cacheService = provider.GetRequiredService<ICacheService>();
        return new CachedReviewService(originalService, cacheService);
    });
    
    // Background Services
    services.AddHostedService<CacheWarmupService>();
    
    // Health Checks
    services.AddHealthChecks()
        .AddNpgSql(configuration.GetConnectionString("DefaultConnection")!, name: "postgresql")
        .AddRedis(configuration.GetSection("Redis:ConnectionString").Value!, name: "redis");
    
    return services;
}
```

### 7.11 Update Health Checks

#### ReadCircle.Api/Controllers/HealthController.cs
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ReadCircle.Core.DTOs.Common;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class HealthController : ControllerBase
{
    private readonly HealthCheckService _healthCheckService;
    
    public HealthController(HealthCheckService healthCheckService)
    {
        _healthCheckService = healthCheckService;
    }
    
    /// <summary>
    /// Get application health status
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetHealth()
    {
        var healthReport = await _healthCheckService.CheckHealthAsync();
        
        var response = new ApiResponse<object>
        {
            Success = healthReport.Status == HealthStatus.Healthy,
            Data = new
            {
                status = healthReport.Status.ToString(),
                totalDuration = healthReport.TotalDuration.TotalMilliseconds,
                checks = healthReport.Entries.Select(entry => new
                {
                    name = entry.Key,
                    status = entry.Value.Status.ToString(),
                    duration = entry.Value.Duration.TotalMilliseconds,
                    description = entry.Value.Description
                })
            },
            Message = healthReport.Status == HealthStatus.Healthy 
                ? "Application is healthy" 
                : "Application has health issues"
        };
        
        var statusCode = healthReport.Status == HealthStatus.Healthy ? 200 : 503;
        return StatusCode(statusCode, response);
    }
}
```

## Acceptance Criteria
- [ ] Redis connection established and configured
- [ ] Cache service interface and implementation working
- [ ] Book search results cached with appropriate expiration
- [ ] User profiles and statistics cached
- [ ] Review data cached appropriately
- [ ] Cache invalidation working when data changes
- [ ] Cache warming service preloading popular data
- [ ] Health checks monitoring Redis connection
- [ ] Cache management endpoints for administration
- [ ] Performance improvement measurable in frequently accessed endpoints

## Next Task
Task 008: Basic Recommendation Engine Implementation

## Estimated Time
3-4 hours
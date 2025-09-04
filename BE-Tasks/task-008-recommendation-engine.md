# Task 008: Basic Recommendation Engine Implementation

## Objective
Implement recommendation algorithms including top-rated books, collaborative filtering, content-based filtering, and prepare for OpenAI integration.

## Prerequisites
- Task 007 completed
- Caching system working
- User favorites and reviews system in place

## Tasks

### 8.1 Create Recommendation DTOs and Models

#### ReadCircle.Core/DTOs/Recommendations/RecommendationDto.cs
```csharp
using ReadCircle.Core.DTOs.Books;

namespace ReadCircle.Core.DTOs.Recommendations;

public class RecommendationDto : BookDto
{
    public string RecommendationType { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
}
```

#### ReadCircle.Core/DTOs/Recommendations/RecommendationRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Recommendations;

public class RecommendationRequest
{
    [Range(1, 50, ErrorMessage = "Count must be between 1 and 50")]
    public int Count { get; set; } = 10;
    
    public string[]? ExcludeGenres { get; set; }
    
    public string[]? IncludeGenres { get; set; }
    
    public decimal? MinRating { get; set; }
    
    public bool ExcludeAlreadyRead { get; set; } = true;
    
    public bool ExcludeFavorites { get; set; } = false;
    
    public RecommendationType Type { get; set; } = RecommendationType.Mixed;
}

public enum RecommendationType
{
    TopRated,
    Collaborative,
    ContentBased,
    LLM,
    Mixed
}
```

#### ReadCircle.Core/DTOs/Recommendations/RecommendationResponse.cs
```csharp
namespace ReadCircle.Core.DTOs.Recommendations;

public class RecommendationResponse
{
    public List<RecommendationDto> Recommendations { get; set; } = new();
    public string Algorithm { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}
```

### 8.2 Create Recommendation Repository Interface and Implementation

#### ReadCircle.Core/Interfaces/Repositories/IRecommendationRepository.cs
```csharp
using ReadCircle.Core.Entities;

namespace ReadCircle.Core.Interfaces.Repositories;

public interface IRecommendationRepository
{
    Task<List<Recommendation>> GetUserRecommendationsAsync(Guid userId, string type);
    Task SaveRecommendationsAsync(List<Recommendation> recommendations);
    Task ClearUserRecommendationsAsync(Guid userId, string type);
    Task<List<Book>> GetTopRatedBooksAsync(int count, string[]? excludeGenres = null, string[]? includeGenres = null, decimal? minRating = null);
    Task<List<Book>> GetCollaborativeRecommendationsAsync(Guid userId, int count, string[]? excludeGenres = null);
    Task<List<Book>> GetContentBasedRecommendationsAsync(Guid userId, int count, string[]? excludeGenres = null);
    Task<List<Guid>> GetUserReadBooksAsync(Guid userId);
    Task<List<Guid>> GetUserFavoriteBooksAsync(Guid userId);
    Task<List<string>> GetUserPreferredGenresAsync(Guid userId);
    Task<List<User>> FindSimilarUsersAsync(Guid userId, int count = 10);
}
```

#### ReadCircle.Infrastructure/Repositories/RecommendationRepository.cs
```csharp
using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class RecommendationRepository : IRecommendationRepository
{
    private readonly ReadCircleDbContext _context;
    
    public RecommendationRepository(ReadCircleDbContext context)
    {
        _context = context;
    }
    
    public async Task<List<Recommendation>> GetUserRecommendationsAsync(Guid userId, string type)
    {
        return await _context.Recommendations
            .Include(r => r.Book)
            .Where(r => r.UserId == userId && r.RecommendationType == type)
            .OrderByDescending(r => r.Score)
            .ToListAsync();
    }
    
    public async Task SaveRecommendationsAsync(List<Recommendation> recommendations)
    {
        _context.Recommendations.AddRange(recommendations);
        await _context.SaveChangesAsync();
    }
    
    public async Task ClearUserRecommendationsAsync(Guid userId, string type)
    {
        var existingRecommendations = await _context.Recommendations
            .Where(r => r.UserId == userId && r.RecommendationType == type)
            .ToListAsync();
        
        _context.Recommendations.RemoveRange(existingRecommendations);
        await _context.SaveChangesAsync();
    }
    
    public async Task<List<Book>> GetTopRatedBooksAsync(int count, string[]? excludeGenres = null, string[]? includeGenres = null, decimal? minRating = null)
    {
        var query = _context.Books.AsQueryable();
        
        // Apply filters
        if (excludeGenres != null && excludeGenres.Length > 0)
        {
            query = query.Where(b => !excludeGenres.Any(eg => b.Genres.Contains(eg)));
        }
        
        if (includeGenres != null && includeGenres.Length > 0)
        {
            query = query.Where(b => includeGenres.Any(ig => b.Genres.Contains(ig)));
        }
        
        if (minRating.HasValue)
        {
            query = query.Where(b => b.AverageRating >= minRating.Value);
        }
        
        return await query
            .Where(b => b.TotalReviews >= 5) // Minimum review threshold for statistical significance
            .OrderByDescending(b => b.AverageRating)
            .ThenByDescending(b => b.TotalReviews)
            .Take(count)
            .ToListAsync();
    }
    
    public async Task<List<Book>> GetCollaborativeRecommendationsAsync(Guid userId, int count, string[]? excludeGenres = null)
    {
        // Find users with similar preferences
        var similarUsers = await FindSimilarUsersAsync(userId, 20);
        var similarUserIds = similarUsers.Select(u => u.UserId).ToList();
        
        if (!similarUserIds.Any())
        {
            return new List<Book>();
        }
        
        // Get books favorited by similar users
        var query = _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => similarUserIds.Contains(uf.UserId))
            .GroupBy(uf => uf.BookId)
            .Select(g => new
            {
                BookId = g.Key,
                Book = g.First().Book,
                FavoriteCount = g.Count()
            })
            .Where(x => x.Book != null);
        
        // Apply genre filters
        if (excludeGenres != null && excludeGenres.Length > 0)
        {
            query = query.Where(x => !excludeGenres.Any(eg => x.Book.Genres.Contains(eg)));
        }
        
        return await query
            .OrderByDescending(x => x.FavoriteCount)
            .ThenByDescending(x => x.Book.AverageRating)
            .Select(x => x.Book)
            .Take(count)
            .ToListAsync();
    }
    
    public async Task<List<Book>> GetContentBasedRecommendationsAsync(Guid userId, int count, string[]? excludeGenres = null)
    {
        // Get user's preferred genres based on favorites and high-rated reviews
        var userGenres = await GetUserPreferredGenresAsync(userId);
        
        if (!userGenres.Any())
        {
            return new List<Book>();
        }
        
        var query = _context.Books
            .Where(b => userGenres.Any(genre => b.Genres.Contains(genre)))
            .Where(b => b.AverageRating >= 3.5m); // Only recommend well-rated books
        
        // Apply genre filters
        if (excludeGenres != null && excludeGenres.Length > 0)
        {
            query = query.Where(b => !excludeGenres.Any(eg => b.Genres.Contains(eg)));
        }
        
        return await query
            .OrderByDescending(b => b.AverageRating)
            .ThenByDescending(b => b.TotalReviews)
            .Take(count)
            .ToListAsync();
    }
    
    public async Task<List<Guid>> GetUserReadBooksAsync(Guid userId)
    {
        return await _context.Reviews
            .Where(r => r.UserId == userId && r.DeletedAt == null)
            .Select(r => r.BookId)
            .Distinct()
            .ToListAsync();
    }
    
    public async Task<List<Guid>> GetUserFavoriteBooksAsync(Guid userId)
    {
        return await _context.UserFavorites
            .Where(uf => uf.UserId == userId)
            .Select(uf => uf.BookId)
            .ToListAsync();
    }
    
    public async Task<List<string>> GetUserPreferredGenresAsync(Guid userId)
    {
        // Get genres from favorites
        var favoriteGenres = await _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => uf.UserId == userId)
            .SelectMany(uf => uf.Book.Genres)
            .ToListAsync();
        
        // Get genres from highly rated reviews (4+ stars)
        var reviewGenres = await _context.Reviews
            .Include(r => r.Book)
            .Where(r => r.UserId == userId && r.Rating >= 4 && r.DeletedAt == null)
            .SelectMany(r => r.Book.Genres)
            .ToListAsync();
        
        // Combine and rank genres by frequency
        var allGenres = favoriteGenres.Concat(reviewGenres);
        
        return allGenres
            .GroupBy(g => g)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .Take(5) // Top 5 preferred genres
            .ToList();
    }
    
    public async Task<List<User>> FindSimilarUsersAsync(Guid userId, int count = 10)
    {
        // Get current user's favorite books
        var userFavorites = await GetUserFavoriteBooksAsync(userId);
        
        if (!userFavorites.Any())
        {
            return new List<User>();
        }
        
        // Find users who have similar favorites
        var similarUsers = await _context.UserFavorites
            .Where(uf => userFavorites.Contains(uf.BookId) && uf.UserId != userId)
            .GroupBy(uf => uf.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                CommonBooks = g.Count()
            })
            .Where(x => x.CommonBooks >= 2) // At least 2 books in common
            .OrderByDescending(x => x.CommonBooks)
            .Take(count)
            .ToListAsync();
        
        var userIds = similarUsers.Select(x => x.UserId).ToList();
        
        return await _context.Users
            .Where(u => userIds.Contains(u.UserId))
            .ToListAsync();
    }
}
```

### 8.3 Create Recommendation Engine Service

#### ReadCircle.Core/Interfaces/Services/IRecommendationService.cs
```csharp
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Recommendations;

namespace ReadCircle.Core.Interfaces.Services;

public interface IRecommendationService
{
    Task<ApiResponse<RecommendationResponse>> GetRecommendationsAsync(Guid userId, RecommendationRequest request);
    Task<ApiResponse<RecommendationResponse>> GetTopRatedRecommendationsAsync(RecommendationRequest request);
    Task<ApiResponse<RecommendationResponse>> GetCollaborativeRecommendationsAsync(Guid userId, RecommendationRequest request);
    Task<ApiResponse<RecommendationResponse>> GetContentBasedRecommendationsAsync(Guid userId, RecommendationRequest request);
    Task GenerateRecommendationsForUserAsync(Guid userId);
    Task GenerateRecommendationsForAllUsersAsync();
}
```

#### ReadCircle.Infrastructure/Services/RecommendationService.cs
```csharp
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class RecommendationService : IRecommendationService
{
    private readonly IRecommendationRepository _recommendationRepository;
    
    public RecommendationService(IRecommendationRepository recommendationRepository)
    {
        _recommendationRepository = recommendationRepository;
    }
    
    public async Task<ApiResponse<RecommendationResponse>> GetRecommendationsAsync(Guid userId, RecommendationRequest request)
    {
        var recommendations = new List<RecommendationDto>();
        var algorithm = "Mixed";
        
        switch (request.Type)
        {
            case RecommendationType.TopRated:
                return await GetTopRatedRecommendationsAsync(request);
            
            case RecommendationType.Collaborative:
                return await GetCollaborativeRecommendationsAsync(userId, request);
            
            case RecommendationType.ContentBased:
                return await GetContentBasedRecommendationsAsync(userId, request);
            
            case RecommendationType.Mixed:
            default:
                // Mix of different recommendation types
                var topRatedCount = request.Count / 3;
                var collaborativeCount = request.Count / 3;
                var contentBasedCount = request.Count - topRatedCount - collaborativeCount;
                
                var topRated = await GetTopRatedBooksAsync(topRatedCount, request);
                var collaborative = await GetCollaborativeBooksAsync(userId, collaborativeCount, request);
                var contentBased = await GetContentBasedBooksAsync(userId, contentBasedCount, request);
                
                recommendations.AddRange(topRated);
                recommendations.AddRange(collaborative);
                recommendations.AddRange(contentBased);
                
                // Remove duplicates and shuffle
                recommendations = recommendations
                    .GroupBy(r => r.BookId)
                    .Select(g => g.First())
                    .OrderBy(x => Guid.NewGuid()) // Simple shuffle
                    .Take(request.Count)
                    .ToList();
                
                break;
        }
        
        var response = new RecommendationResponse
        {
            Recommendations = recommendations,
            Algorithm = algorithm,
            GeneratedAt = DateTime.UtcNow,
            Metadata = new Dictionary<string, object>
            {
                { "requestedCount", request.Count },
                { "actualCount", recommendations.Count },
                { "userId", userId }
            }
        };
        
        return ApiResponse<RecommendationResponse>.SuccessResult(response, "Recommendations generated successfully");
    }
    
    public async Task<ApiResponse<RecommendationResponse>> GetTopRatedRecommendationsAsync(RecommendationRequest request)
    {
        var books = await _recommendationRepository.GetTopRatedBooksAsync(
            request.Count,
            request.ExcludeGenres,
            request.IncludeGenres,
            request.MinRating);
        
        var recommendations = books.Select(book => new RecommendationDto
        {
            BookId = book.BookId,
            Title = book.Title,
            Author = book.Author,
            Description = book.Description,
            CoverImageUrl = book.CoverImageUrl,
            Genres = book.Genres,
            PublishedYear = book.PublishedYear,
            AverageRating = book.AverageRating,
            TotalReviews = book.TotalReviews,
            CreatedAt = book.CreatedAt,
            RecommendationType = "TopRated",
            Score = book.AverageRating / 5.0m, // Normalize to 0-1
            Reason = $"Top rated book with {book.AverageRating:F1} stars from {book.TotalReviews} reviews",
            GeneratedAt = DateTime.UtcNow
        }).ToList();
        
        var response = new RecommendationResponse
        {
            Recommendations = recommendations,
            Algorithm = "TopRated",
            GeneratedAt = DateTime.UtcNow,
            Metadata = new Dictionary<string, object>
            {
                { "requestedCount", request.Count },
                { "actualCount", recommendations.Count }
            }
        };
        
        return ApiResponse<RecommendationResponse>.SuccessResult(response, "Top rated recommendations generated successfully");
    }
    
    public async Task<ApiResponse<RecommendationResponse>> GetCollaborativeRecommendationsAsync(Guid userId, RecommendationRequest request)
    {
        var books = await _recommendationRepository.GetCollaborativeRecommendationsAsync(
            userId,
            request.Count,
            request.ExcludeGenres);
        
        if (request.ExcludeAlreadyRead)
        {
            var readBooks = await _recommendationRepository.GetUserReadBooksAsync(userId);
            books = books.Where(b => !readBooks.Contains(b.BookId)).ToList();
        }
        
        if (request.ExcludeFavorites)
        {
            var favoriteBooks = await _recommendationRepository.GetUserFavoriteBooksAsync(userId);
            books = books.Where(b => !favoriteBooks.Contains(b.BookId)).ToList();
        }
        
        var recommendations = books.Take(request.Count).Select(book => new RecommendationDto
        {
            BookId = book.BookId,
            Title = book.Title,
            Author = book.Author,
            Description = book.Description,
            CoverImageUrl = book.CoverImageUrl,
            Genres = book.Genres,
            PublishedYear = book.PublishedYear,
            AverageRating = book.AverageRating,
            TotalReviews = book.TotalReviews,
            CreatedAt = book.CreatedAt,
            RecommendationType = "Collaborative",
            Score = Math.Min(1.0m, book.AverageRating / 5.0m + 0.2m), // Boost collaborative recommendations
            Reason = "Recommended based on users with similar preferences",
            GeneratedAt = DateTime.UtcNow
        }).ToList();
        
        var response = new RecommendationResponse
        {
            Recommendations = recommendations,
            Algorithm = "Collaborative",
            GeneratedAt = DateTime.UtcNow,
            Metadata = new Dictionary<string, object>
            {
                { "requestedCount", request.Count },
                { "actualCount", recommendations.Count },
                { "userId", userId }
            }
        };
        
        return ApiResponse<RecommendationResponse>.SuccessResult(response, "Collaborative recommendations generated successfully");
    }
    
    public async Task<ApiResponse<RecommendationResponse>> GetContentBasedRecommendationsAsync(Guid userId, RecommendationRequest request)
    {
        var userGenres = await _recommendationRepository.GetUserPreferredGenresAsync(userId);
        var books = await _recommendationRepository.GetContentBasedRecommendationsAsync(
            userId,
            request.Count,
            request.ExcludeGenres);
        
        if (request.ExcludeAlreadyRead)
        {
            var readBooks = await _recommendationRepository.GetUserReadBooksAsync(userId);
            books = books.Where(b => !readBooks.Contains(b.BookId)).ToList();
        }
        
        if (request.ExcludeFavorites)
        {
            var favoriteBooks = await _recommendationRepository.GetUserFavoriteBooksAsync(userId);
            books = books.Where(b => !favoriteBooks.Contains(b.BookId)).ToList();
        }
        
        var recommendations = books.Take(request.Count).Select(book => new RecommendationDto
        {
            BookId = book.BookId,
            Title = book.Title,
            Author = book.Author,
            Description = book.Description,
            CoverImageUrl = book.CoverImageUrl,
            Genres = book.Genres,
            PublishedYear = book.PublishedYear,
            AverageRating = book.AverageRating,
            TotalReviews = book.TotalReviews,
            CreatedAt = book.CreatedAt,
            RecommendationType = "ContentBased",
            Score = CalculateContentBasedScore(book, userGenres),
            Reason = GenerateContentBasedReason(book, userGenres),
            GeneratedAt = DateTime.UtcNow
        }).ToList();
        
        var response = new RecommendationResponse
        {
            Recommendations = recommendations,
            Algorithm = "ContentBased",
            GeneratedAt = DateTime.UtcNow,
            Metadata = new Dictionary<string, object>
            {
                { "requestedCount", request.Count },
                { "actualCount", recommendations.Count },
                { "userId", userId },
                { "userPreferredGenres", userGenres }
            }
        };
        
        return ApiResponse<RecommendationResponse>.SuccessResult(response, "Content-based recommendations generated successfully");
    }
    
    public async Task GenerateRecommendationsForUserAsync(Guid userId)
    {
        var request = new RecommendationRequest { Count = 20 };
        
        // Generate different types of recommendations
        var types = new[] { "TopRated", "Collaborative", "ContentBased" };
        
        foreach (var type in types)
        {
            await _recommendationRepository.ClearUserRecommendationsAsync(userId, type);
            
            List<RecommendationDto> recommendations = type switch
            {
                "TopRated" => (await GetTopRatedRecommendationsAsync(request)).Data!.Recommendations,
                "Collaborative" => (await GetCollaborativeRecommendationsAsync(userId, request)).Data!.Recommendations,
                "ContentBased" => (await GetContentBasedRecommendationsAsync(userId, request)).Data!.Recommendations,
                _ => new List<RecommendationDto>()
            };
            
            var entities = recommendations.Select(r => new Recommendation
            {
                UserId = userId,
                BookId = r.BookId,
                RecommendationType = type,
                Score = r.Score,
                GeneratedAt = DateTime.UtcNow
            }).ToList();
            
            if (entities.Any())
            {
                await _recommendationRepository.SaveRecommendationsAsync(entities);
            }
        }
    }
    
    public async Task GenerateRecommendationsForAllUsersAsync()
    {
        // This would be called by a background service
        // Implementation depends on user base size and performance requirements
        throw new NotImplementedException("Batch recommendation generation for all users");
    }
    
    private async Task<List<RecommendationDto>> GetTopRatedBooksAsync(int count, RecommendationRequest request)
    {
        var result = await GetTopRatedRecommendationsAsync(new RecommendationRequest
        {
            Count = count,
            ExcludeGenres = request.ExcludeGenres,
            IncludeGenres = request.IncludeGenres,
            MinRating = request.MinRating
        });
        
        return result.Data?.Recommendations ?? new List<RecommendationDto>();
    }
    
    private async Task<List<RecommendationDto>> GetCollaborativeBooksAsync(Guid userId, int count, RecommendationRequest request)
    {
        var result = await GetCollaborativeRecommendationsAsync(userId, new RecommendationRequest
        {
            Count = count,
            ExcludeGenres = request.ExcludeGenres,
            ExcludeAlreadyRead = request.ExcludeAlreadyRead,
            ExcludeFavorites = request.ExcludeFavorites
        });
        
        return result.Data?.Recommendations ?? new List<RecommendationDto>();
    }
    
    private async Task<List<RecommendationDto>> GetContentBasedBooksAsync(Guid userId, int count, RecommendationRequest request)
    {
        var result = await GetContentBasedRecommendationsAsync(userId, new RecommendationRequest
        {
            Count = count,
            ExcludeGenres = request.ExcludeGenres,
            ExcludeAlreadyRead = request.ExcludeAlreadyRead,
            ExcludeFavorites = request.ExcludeFavorites
        });
        
        return result.Data?.Recommendations ?? new List<RecommendationDto>();
    }
    
    private static decimal CalculateContentBasedScore(Book book, List<string> userGenres)
    {
        var genreMatch = book.Genres.Count(g => userGenres.Contains(g));
        var genreScore = Math.Min(1.0m, genreMatch / (decimal)Math.Max(1, userGenres.Count));
        var ratingScore = book.AverageRating / 5.0m;
        
        return (genreScore * 0.7m) + (ratingScore * 0.3m);
    }
    
    private static string GenerateContentBasedReason(Book book, List<string> userGenres)
    {
        var matchingGenres = book.Genres.Where(g => userGenres.Contains(g)).ToList();
        
        if (matchingGenres.Any())
        {
            var genreList = string.Join(", ", matchingGenres);
            return $"Recommended because you enjoy {genreList} books";
        }
        
        return "Recommended based on your reading preferences";
    }
}
```

### 8.4 Create Recommendations Controller

#### ReadCircle.Api/Controllers/RecommendationsController.cs
```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Interfaces.Services;
using System.Security.Claims;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class RecommendationsController : ControllerBase
{
    private readonly IRecommendationService _recommendationService;
    
    public RecommendationsController(IRecommendationService recommendationService)
    {
        _recommendationService = recommendationService;
    }
    
    /// <summary>
    /// Get personalized recommendations for authenticated user
    /// </summary>
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetRecommendations([FromQuery] RecommendationRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _recommendationService.GetRecommendationsAsync(userId.Value, request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get top-rated book recommendations (public endpoint)
    /// </summary>
    [HttpGet("top-rated")]
    public async Task<IActionResult> GetTopRated([FromQuery] RecommendationRequest request)
    {
        var result = await _recommendationService.GetTopRatedRecommendationsAsync(request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get collaborative filtering recommendations
    /// </summary>
    [HttpGet("collaborative")]
    [Authorize]
    public async Task<IActionResult> GetCollaborative([FromQuery] RecommendationRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _recommendationService.GetCollaborativeRecommendationsAsync(userId.Value, request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get content-based recommendations
    /// </summary>
    [HttpGet("content-based")]
    [Authorize]
    public async Task<IActionResult> GetContentBased([FromQuery] RecommendationRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _recommendationService.GetContentBasedRecommendationsAsync(userId.Value, request);
        return Ok(result);
    }
    
    /// <summary>
    /// Generate fresh recommendations for current user
    /// </summary>
    [HttpPost("generate")]
    [Authorize]
    public async Task<IActionResult> GenerateRecommendations()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        await _recommendationService.GenerateRecommendationsForUserAsync(userId.Value);
        
        return Ok(new { message = "Recommendations generated successfully" });
    }
    
    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
```

### 8.5 Create Cached Recommendation Service

#### ReadCircle.Infrastructure/Services/CachedRecommendationService.cs
```csharp
using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class CachedRecommendationService : IRecommendationService
{
    private readonly IRecommendationService _recommendationService;
    private readonly ICacheService _cacheService;
    
    public CachedRecommendationService(IRecommendationService recommendationService, ICacheService cacheService)
    {
        _recommendationService = recommendationService;
        _cacheService = cacheService;
    }
    
    public async Task<ApiResponse<RecommendationResponse>> GetRecommendationsAsync(Guid userId, RecommendationRequest request)
    {
        var cacheKey = string.Format(CacheKeys.UserRecommendations, userId, GenerateRequestHash(request));
        
        var cached = await _cacheService.GetAsync<ApiResponse<RecommendationResponse>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _recommendationService.GetRecommendationsAsync(userId, request);
        
        if (result.Success)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Long);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<RecommendationResponse>> GetTopRatedRecommendationsAsync(RecommendationRequest request)
    {
        var cacheKey = string.Format(CacheKeys.TopRecommendations, GenerateRequestHash(request));
        
        var cached = await _cacheService.GetAsync<ApiResponse<RecommendationResponse>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _recommendationService.GetTopRatedRecommendationsAsync(request);
        
        if (result.Success)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.VeryLong);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<RecommendationResponse>> GetCollaborativeRecommendationsAsync(Guid userId, RecommendationRequest request)
    {
        var cacheKey = string.Format(CacheKeys.UserRecommendations, userId, $"collaborative_{GenerateRequestHash(request)}");
        
        var cached = await _cacheService.GetAsync<ApiResponse<RecommendationResponse>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _recommendationService.GetCollaborativeRecommendationsAsync(userId, request);
        
        if (result.Success)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Long);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<RecommendationResponse>> GetContentBasedRecommendationsAsync(Guid userId, RecommendationRequest request)
    {
        var cacheKey = string.Format(CacheKeys.UserRecommendations, userId, $"content_{GenerateRequestHash(request)}");
        
        var cached = await _cacheService.GetAsync<ApiResponse<RecommendationResponse>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _recommendationService.GetContentBasedRecommendationsAsync(userId, request);
        
        if (result.Success)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Long);
        }
        
        return result;
    }
    
    public async Task GenerateRecommendationsForUserAsync(Guid userId)
    {
        await _recommendationService.GenerateRecommendationsForUserAsync(userId);
        
        // Invalidate user recommendation caches
        await _cacheService.RemoveByPatternAsync($"user:recommendations:{userId}:*");
    }
    
    public async Task GenerateRecommendationsForAllUsersAsync()
    {
        await _recommendationService.GenerateRecommendationsForAllUsersAsync();
        
        // Clear all recommendation caches
        await _cacheService.RemoveByPatternAsync("user:recommendations:*");
        await _cacheService.RemoveByPatternAsync("recommendations:top:*");
    }
    
    private static string GenerateRequestHash(RecommendationRequest request)
    {
        var hashData = new
        {
            request.Count,
            request.ExcludeGenres,
            request.IncludeGenres,
            request.MinRating,
            request.ExcludeAlreadyRead,
            request.ExcludeFavorites,
            request.Type
        };
        
        return System.Text.Json.JsonSerializer.Serialize(hashData).GetHashCode().ToString();
    }
}
```

### 8.6 Create Background Recommendation Generation Service

#### ReadCircle.Infrastructure/Services/RecommendationGenerationService.cs
```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReadCircle.Core.Interfaces.Services;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Services;

public class RecommendationGenerationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RecommendationGenerationService> _logger;
    
    public RecommendationGenerationService(IServiceProvider serviceProvider, ILogger<RecommendationGenerationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait for application to start
        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await GenerateRecommendationsForActiveUsers();
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken); // Run daily
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while generating recommendations");
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }
    
    private async Task GenerateRecommendationsForActiveUsers()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReadCircleDbContext>();
        var recommendationService = scope.ServiceProvider.GetRequiredService<IRecommendationService>();
        
        _logger.LogInformation("Starting recommendation generation for active users");
        
        // Get users who have been active in the last 30 days
        var activeUsers = await context.Users
            .Where(u => u.IsActive && 
                       (u.Reviews.Any(r => r.CreatedAt >= DateTime.UtcNow.AddDays(-30)) ||
                        u.Favorites.Any(f => f.CreatedAt >= DateTime.UtcNow.AddDays(-30))))
            .Select(u => u.UserId)
            .Take(100) // Process 100 users at a time
            .ToListAsync();
        
        foreach (var userId in activeUsers)
        {
            try
            {
                await recommendationService.GenerateRecommendationsForUserAsync(userId);
                await Task.Delay(1000, CancellationToken.None); // Rate limiting
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating recommendations for user {UserId}", userId);
            }
        }
        
        _logger.LogInformation("Completed recommendation generation for {UserCount} users", activeUsers.Count);
    }
}
```

### 8.7 Register Recommendation Services

#### Update ReadCircle.Api/Extensions/ServiceCollectionExtensions.cs
```csharp
// Add to AddInfrastructureServices method:
services.AddScoped<IRecommendationRepository, RecommendationRepository>();

// Original service
services.AddScoped<RecommendationService>();

// Cached decorator
services.AddScoped<IRecommendationService>(provider =>
{
    var originalService = provider.GetRequiredService<RecommendationService>();
    var cacheService = provider.GetRequiredService<ICacheService>();
    return new CachedRecommendationService(originalService, cacheService);
});

// Background service
services.AddHostedService<RecommendationGenerationService>();
```

## Acceptance Criteria
- [ ] Top-rated books recommendation algorithm working
- [ ] Collaborative filtering recommendations based on similar users
- [ ] Content-based recommendations using user preferences
- [ ] Mixed recommendation algorithm combining multiple approaches
- [ ] Caching of recommendation results for performance
- [ ] Background service generating recommendations for active users
- [ ] Recommendation endpoints secured and tested
- [ ] Score calculation and reasoning for recommendations
- [ ] Filtering options (exclude genres, already read books, etc.)
- [ ] Performance optimized for real-time requests

## Next Task
Task 009: OpenAI Integration for Enhanced Recommendations

## Estimated Time
4-5 hours
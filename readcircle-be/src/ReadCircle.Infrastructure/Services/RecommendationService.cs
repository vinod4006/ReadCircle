using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class RecommendationService : IRecommendationService
{
    private readonly IRecommendationRepository _recommendationRepository;
    private readonly LLMRecommendationService _llmService;
    
    public RecommendationService(
        IRecommendationRepository recommendationRepository,
        LLMRecommendationService llmService)
    {
        _recommendationRepository = recommendationRepository;
        _llmService = llmService;
    }
    
    // Task 008 methods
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
            
            case RecommendationType.LLM:
                return await GetLLMRecommendationsAsync(userId, request);
            
            case RecommendationType.Mixed:
            default:
                // Updated mix including LLM
                var topRatedCount = request.Count / 4;
                var collaborativeCount = request.Count / 4;
                var contentBasedCount = request.Count / 4;
                var llmCount = request.Count - topRatedCount - collaborativeCount - contentBasedCount;
                
                var topRated = await GetTopRatedBooksAsync(topRatedCount, request);
                var collaborative = await GetCollaborativeBooksAsync(userId, collaborativeCount, request);
                var contentBased = await GetContentBasedBooksAsync(userId, contentBasedCount, request);
                var llmRecommendations = await GetLLMBooksAsync(userId, llmCount, request);
                
                recommendations.AddRange(topRated);
                recommendations.AddRange(collaborative);
                recommendations.AddRange(contentBased);
                recommendations.AddRange(llmRecommendations);
                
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
    
    public async Task<ApiResponse<RecommendationResponse>> GetLLMRecommendationsAsync(Guid userId, RecommendationRequest request)
    {
        return await _llmService.GetLLMRecommendationsAsync(userId, request);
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
        
        // Generate different types of recommendations including LLM
        var types = new[] { "TopRated", "Collaborative", "ContentBased", "LLM" };
        
        foreach (var type in types)
        {
            await _recommendationRepository.ClearUserRecommendationsAsync(userId, type);
            
            List<RecommendationDto> recommendations = type switch
            {
                "TopRated" => (await GetTopRatedRecommendationsAsync(request)).Data!.Recommendations,
                "Collaborative" => (await GetCollaborativeRecommendationsAsync(userId, request)).Data!.Recommendations,
                "ContentBased" => (await GetContentBasedRecommendationsAsync(userId, request)).Data!.Recommendations,
                "LLM" => (await GetLLMRecommendationsAsync(userId, request)).Data?.Recommendations ?? new List<RecommendationDto>(),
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
    
    // Legacy method implementations
    public async Task<ApiResponse<PagedResult<BookDto>>> GetUserRecommendationsAsync(Guid userId, int page, int pageSize)
    {
        var recommendations = await _recommendationRepository.GetUserRecommendationsAsync(userId, page, pageSize);
        
        var bookDtos = recommendations.Select(r => new BookDto
        {
            BookId = r.Book.BookId,
            Title = r.Book.Title,
            Author = r.Book.Author,
            Description = r.Book.Description,
            CoverImageUrl = r.Book.CoverImageUrl,
            Genres = r.Book.Genres,
            PublishedYear = r.Book.PublishedYear,
            AverageRating = r.Book.AverageRating,
            TotalReviews = r.Book.TotalReviews,
            CreatedAt = r.Book.CreatedAt
        }).ToList();
        
        var result = new PagedResult<BookDto>
        {
            Items = bookDtos,
            TotalCount = bookDtos.Count, // This would need proper pagination in real implementation
            Page = page,
            PageSize = pageSize
        };
        
        return ApiResponse<PagedResult<BookDto>>.SuccessResult(result, "Recommendations retrieved successfully");
    }
    
    public async Task<ApiResponse> GenerateRecommendationsAsync(Guid userId)
    {
        await GenerateRecommendationsForUserAsync(userId);
        return ApiResponse.SuccessResult("Recommendations generated successfully");
    }
    
    public async Task<ApiResponse> MarkRecommendationAsViewedAsync(Guid userId, Guid recommendationId)
    {
        await _recommendationRepository.MarkAsViewedAsync(recommendationId);
        return ApiResponse.SuccessResult("Recommendation marked as viewed");
    }
    
    // Helper methods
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
    
    private async Task<List<RecommendationDto>> GetLLMBooksAsync(Guid userId, int count, RecommendationRequest request)
    {
        if (count <= 0) return new List<RecommendationDto>();
        
        try
        {
            var result = await GetLLMRecommendationsAsync(userId, new RecommendationRequest { Count = count });
            return result.Data?.Recommendations ?? new List<RecommendationDto>();
        }
        catch
        {
            // Fallback to other recommendations if LLM fails
            return new List<RecommendationDto>();
        }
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
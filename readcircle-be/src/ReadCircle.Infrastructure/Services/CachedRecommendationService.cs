using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.DTOs.Books;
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
    
    // Task 008 and 009 methods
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
    
    public async Task<ApiResponse<RecommendationResponse>> GetLLMRecommendationsAsync(Guid userId, RecommendationRequest request)
    {
        var cacheKey = string.Format(CacheKeys.UserRecommendations, userId, $"llm_{GenerateRequestHash(request)}");
        
        var cached = await _cacheService.GetAsync<ApiResponse<RecommendationResponse>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _recommendationService.GetLLMRecommendationsAsync(userId, request);
        
        if (result.Success)
        {
            // Cache LLM recommendations for longer due to cost
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.VeryLong);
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
    
    // Legacy method implementations
    public async Task<ApiResponse<PagedResult<BookDto>>> GetUserRecommendationsAsync(Guid userId, int page, int pageSize)
    {
        return await _recommendationService.GetUserRecommendationsAsync(userId, page, pageSize);
    }
    
    public async Task<ApiResponse> GenerateRecommendationsAsync(Guid userId)
    {
        var result = await _recommendationService.GenerateRecommendationsAsync(userId);
        
        // Invalidate user recommendation caches
        await _cacheService.RemoveByPatternAsync($"user:recommendations:{userId}:*");
        
        return result;
    }
    
    public async Task<ApiResponse> MarkRecommendationAsViewedAsync(Guid userId, Guid recommendationId)
    {
        return await _recommendationService.MarkRecommendationAsViewedAsync(userId, recommendationId);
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
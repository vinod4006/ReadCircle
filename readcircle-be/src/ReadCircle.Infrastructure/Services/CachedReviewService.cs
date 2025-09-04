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
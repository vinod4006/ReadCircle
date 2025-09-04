using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Auth;
using ReadCircle.Core.DTOs.Books;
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
    
    // Legacy method implementations
    public async Task<ApiResponse<UserDto>> GetUserByIdAsync(Guid id)
    {
        return await _userService.GetUserByIdAsync(id);
    }
    
    public async Task<ApiResponse<UserDto>> GetUserByUsernameAsync(string username)
    {
        return await _userService.GetUserByUsernameAsync(username);
    }
    
    public async Task<ApiResponse<UserDto>> UpdateUserAsync(Guid userId, UpdateUserRequest request)
    {
        var result = await _userService.UpdateUserAsync(userId, request);
        
        if (result.Success)
        {
            await InvalidateUserCache(userId);
        }
        
        return result;
    }
    
    public async Task<ApiResponse> DeleteUserAsync(Guid userId)
    {
        var result = await _userService.DeleteUserAsync(userId);
        
        if (result.Success)
        {
            await InvalidateUserCache(userId);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<PagedResult<BookDto>>> GetUserFavoritesLegacyAsync(Guid userId, int page, int pageSize)
    {
        return await _userService.GetUserFavoritesLegacyAsync(userId, page, pageSize);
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
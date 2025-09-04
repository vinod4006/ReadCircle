using ReadCircle.Core.DTOs.Auth;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Entities;
using System.Security.Claims;

namespace ReadCircle.Core.Interfaces.Services;

public interface IAuthService
{
    Task<ApiResponse<AuthResponse>> RegisterAsync(RegisterRequest request);
    Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request);
    Task<ApiResponse<AuthResponse>> RefreshTokenAsync(RefreshTokenRequest request);
    Task<ApiResponse<object>> LogoutAsync(string refreshToken);
    Task<ApiResponse<UserDto>> GetCurrentUserAsync(Guid userId);
}

public interface ITokenService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    Task<string> StoreRefreshTokenAsync(Guid userId, string refreshToken);
    Task<bool> ValidateRefreshTokenAsync(string refreshToken);
    Task RevokeRefreshTokenAsync(string refreshToken);
    Task RevokeAllUserTokensAsync(Guid userId);
}

public interface IBookService
{
    Task<PaginatedResponse<BookDto>> GetBooksAsync(BookSearchRequest request);
    Task<ApiResponse<BookDetailDto>> GetBookByIdAsync(Guid bookId, Guid? userId = null);
    Task<ApiResponse<List<string>>> GetGenresAsync();
    
    // Legacy methods for backward compatibility
    Task<ApiResponse<BookDto>> GetBookByISBNAsync(string isbn);
    Task<ApiResponse<PagedResult<BookDto>>> SearchBooksAsync(BookSearchRequest request);
    Task<ApiResponse<BookDto>> CreateBookAsync(CreateBookRequest request);
    Task<ApiResponse<BookDto>> UpdateBookAsync(Guid id, UpdateBookRequest request);
    Task<ApiResponse> DeleteBookAsync(Guid id);
    Task<ApiResponse<PagedResult<BookDto>>> GetBooksAsync(int page, int pageSize);
    Task<ApiResponse<BookDto>> GetBookByIdAsync(Guid id);
}

public interface IReviewService
{
    Task<PaginatedResponse<ReviewDto>> GetReviewsAsync(ReviewSearchRequest request);
    Task<ApiResponse<ReviewDto>> GetReviewByIdAsync(Guid reviewId);
    Task<ApiResponse<ReviewDto>> CreateReviewAsync(CreateReviewRequest request, Guid userId);
    Task<ApiResponse<ReviewDto>> UpdateReviewAsync(Guid reviewId, UpdateReviewRequest request, Guid userId);
    Task<ApiResponse<object>> DeleteReviewAsync(Guid reviewId, Guid userId);
    Task<ApiResponse<List<ReviewDto>>> GetUserReviewsAsync(Guid userId);
    Task<ApiResponse<ReviewDto>> GetUserReviewForBookAsync(Guid userId, Guid bookId);
}

public interface IUserService
{
    // Task 006 methods
    Task<ApiResponse<UserProfileDto>> GetUserProfileAsync(Guid userId);
    Task<ApiResponse<UserProfileDto>> UpdateUserProfileAsync(Guid userId, UpdateProfileRequest request);
    Task<ApiResponse<object>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
    Task<PaginatedResponse<FavoriteBookDto>> GetUserFavoritesAsync(Guid userId, FavoritesRequest request);
    Task<ApiResponse<object>> AddToFavoritesAsync(Guid userId, Guid bookId);
    Task<ApiResponse<object>> RemoveFromFavoritesAsync(Guid userId, Guid bookId);
    Task<ApiResponse<bool>> IsBookFavoriteAsync(Guid userId, Guid bookId);
    
    // Legacy methods for backward compatibility
    Task<ApiResponse<UserDto>> GetUserByIdAsync(Guid id);
    Task<ApiResponse<UserDto>> GetUserByUsernameAsync(string username);
    Task<ApiResponse<UserDto>> UpdateUserAsync(Guid userId, UpdateUserRequest request);
    Task<ApiResponse> DeleteUserAsync(Guid userId);
    Task<ApiResponse<PagedResult<BookDto>>> GetUserFavoritesLegacyAsync(Guid userId, int page, int pageSize);
}

public interface IRecommendationService
{
    // Task 008 & 009 methods
    Task<ApiResponse<RecommendationResponse>> GetRecommendationsAsync(Guid userId, RecommendationRequest request);
    Task<ApiResponse<RecommendationResponse>> GetTopRatedRecommendationsAsync(RecommendationRequest request);
    Task<ApiResponse<RecommendationResponse>> GetCollaborativeRecommendationsAsync(Guid userId, RecommendationRequest request);
    Task<ApiResponse<RecommendationResponse>> GetContentBasedRecommendationsAsync(Guid userId, RecommendationRequest request);
    Task<ApiResponse<RecommendationResponse>> GetLLMRecommendationsAsync(Guid userId, RecommendationRequest request); // Task 009
    Task GenerateRecommendationsForUserAsync(Guid userId);
    Task GenerateRecommendationsForAllUsersAsync();
    
    // Legacy methods for backward compatibility
    Task<ApiResponse<PagedResult<BookDto>>> GetUserRecommendationsAsync(Guid userId, int page, int pageSize);
    Task<ApiResponse> GenerateRecommendationsAsync(Guid userId);
    Task<ApiResponse> MarkRecommendationAsViewedAsync(Guid userId, Guid recommendationId);
}

public class UpdateUserRequest
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Bio { get; set; }
    public string? ProfileImageUrl { get; set; }
}
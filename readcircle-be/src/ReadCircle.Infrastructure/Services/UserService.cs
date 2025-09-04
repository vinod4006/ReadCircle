using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Auth;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IReviewRepository _reviewRepository;
    
    public UserService(IUserRepository userRepository, IReviewRepository reviewRepository)
    {
        _userRepository = userRepository;
        _reviewRepository = reviewRepository;
    }
    
    public async Task<ApiResponse<UserProfileDto>> GetUserProfileAsync(Guid userId)
    {
        var user = await _userRepository.GetUserByIdAsync(userId);
        if (user == null)
        {
            return ApiResponse<UserProfileDto>.ErrorResult("User not found");
        }
        
        var stats = await _userRepository.GetUserStatsAsync(userId);
        
        var profile = new UserProfileDto
        {
            UserId = user.UserId,
            Email = user.Email,
            Name = user.Name,
            CreatedAt = user.CreatedAt,
            Stats = stats
        };
        
        return ApiResponse<UserProfileDto>.SuccessResult(profile, "User profile retrieved successfully");
    }
    
    public async Task<ApiResponse<UserProfileDto>> UpdateUserProfileAsync(Guid userId, UpdateProfileRequest request)
    {
        var user = await _userRepository.GetUserByIdAsync(userId);
        if (user == null)
        {
            return ApiResponse<UserProfileDto>.ErrorResult("User not found");
        }
        
        // Check if email is already taken by another user
        if (user.Email.ToLower() != request.Email.ToLower())
        {
            var existingUser = await _userRepository.GetUserByEmailAsync(request.Email);
            if (existingUser != null && existingUser.UserId != userId)
            {
                return ApiResponse<UserProfileDto>.ErrorResult("Email is already taken");
            }
        }
        
        // Update user information
        user.Name = request.Name;
        user.Email = request.Email.ToLower();
        user.UpdatedAt = DateTime.UtcNow;
        
        await _userRepository.UpdateUserAsync(user);
        
        // Get updated profile
        var stats = await _userRepository.GetUserStatsAsync(userId);
        var profile = new UserProfileDto
        {
            UserId = user.UserId,
            Email = user.Email,
            Name = user.Name,
            CreatedAt = user.CreatedAt,
            Stats = stats
        };
        
        return ApiResponse<UserProfileDto>.SuccessResult(profile, "Profile updated successfully");
    }
    
    public async Task<ApiResponse<object>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        var user = await _userRepository.GetUserByIdAsync(userId);
        if (user == null)
        {
            return ApiResponse<object>.ErrorResult("User not found");
        }
        
        // Verify current password
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
        {
            return ApiResponse<object>.ErrorResult("Current password is incorrect");
        }
        
        // Update password
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        
        await _userRepository.UpdateUserAsync(user);
        
        return ApiResponse<object>.SuccessResult(null, "Password changed successfully");
    }
    
    public async Task<PaginatedResponse<FavoriteBookDto>> GetUserFavoritesAsync(Guid userId, FavoritesRequest request)
    {
        var result = await _userRepository.GetUserFavoritesAsync(userId, request);
        
        var favoriteBookDtos = new List<FavoriteBookDto>();
        
        foreach (var favorite in result.Data!)
        {
            // Check if user has reviewed this book
            var userReview = await _reviewRepository.GetUserReviewForBookAsync(userId, favorite.BookId);
            
            var favoriteDto = new FavoriteBookDto
            {
                BookId = favorite.Book.BookId,
                Title = favorite.Book.Title,
                Author = favorite.Book.Author,
                Description = favorite.Book.Description,
                CoverImageUrl = favorite.Book.CoverImageUrl,
                Genres = favorite.Book.Genres,
                PublishedYear = favorite.Book.PublishedYear,
                AverageRating = favorite.Book.AverageRating,
                TotalReviews = favorite.Book.TotalReviews,
                CreatedAt = favorite.Book.CreatedAt,
                FavoritedAt = favorite.CreatedAt,
                HasUserReview = userReview != null,
                UserRating = userReview?.Rating
            };
            
            favoriteBookDtos.Add(favoriteDto);
        }
        
        return PaginatedResponse<FavoriteBookDto>.Create(
            favoriteBookDtos,
            result.Page,
            result.PageSize,
            result.TotalCount,
            "User favorites retrieved successfully"
        );
    }
    
    public async Task<ApiResponse<object>> AddToFavoritesAsync(Guid userId, Guid bookId)
    {
        var success = await _userRepository.AddToFavoritesAsync(userId, bookId);
        
        if (!success)
        {
            return ApiResponse<object>.ErrorResult("Book is already in favorites or book not found");
        }
        
        return ApiResponse<object>.SuccessResult(null, "Book added to favorites successfully");
    }
    
    public async Task<ApiResponse<object>> RemoveFromFavoritesAsync(Guid userId, Guid bookId)
    {
        var success = await _userRepository.RemoveFromFavoritesAsync(userId, bookId);
        
        if (!success)
        {
            return ApiResponse<object>.ErrorResult("Book is not in favorites");
        }
        
        return ApiResponse<object>.SuccessResult(null, "Book removed from favorites successfully");
    }
    
    public async Task<ApiResponse<bool>> IsBookFavoriteAsync(Guid userId, Guid bookId)
    {
        var isFavorite = await _userRepository.IsBookFavoriteAsync(userId, bookId);
        return ApiResponse<bool>.SuccessResult(isFavorite, "Favorite status retrieved successfully");
    }
    
    // Legacy method implementations for backward compatibility
    public async Task<ApiResponse<UserDto>> GetUserByIdAsync(Guid id)
    {
        var user = await _userRepository.GetUserByIdAsync(id);
        if (user == null)
        {
            return ApiResponse<UserDto>.ErrorResult("User not found");
        }
        
        var userDto = new UserDto
        {
            UserId = user.UserId,
            Email = user.Email,
            Name = user.Name,
            CreatedAt = user.CreatedAt
        };
        
        return ApiResponse<UserDto>.SuccessResult(userDto, "User retrieved successfully");
    }
    
    public async Task<ApiResponse<UserDto>> GetUserByUsernameAsync(string username)
    {
        // For now, search by name since we don't have username field in Task 006
        throw new NotImplementedException("Username-based lookup not implemented in Task 006");
    }
    
    public async Task<ApiResponse<UserDto>> UpdateUserAsync(Guid userId, UpdateUserRequest request)
    {
        // Legacy method - redirect to new implementation
        throw new NotImplementedException("Legacy update method not fully implemented");
    }
    
    public async Task<ApiResponse> DeleteUserAsync(Guid userId)
    {
        throw new NotImplementedException("User deletion not implemented in Task 006");
    }
    
    public async Task<ApiResponse<PagedResult<BookDto>>> GetUserFavoritesLegacyAsync(Guid userId, int page, int pageSize)
    {
        var request = new FavoritesRequest { Page = page, PageSize = pageSize };
        var result = await GetUserFavoritesAsync(userId, request);
        
        var bookDtos = result.Data!.Select(f => new BookDto
        {
            BookId = f.BookId,
            Title = f.Title,
            Author = f.Author,
            Description = f.Description,
            CoverImageUrl = f.CoverImageUrl,
            Genres = f.Genres,
            PublishedYear = f.PublishedYear,
            AverageRating = f.AverageRating,
            TotalReviews = f.TotalReviews,
            CreatedAt = f.CreatedAt
        }).ToList();
        
        var pagedResult = new PagedResult<BookDto>
        {
            Items = bookDtos,
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
        
        return ApiResponse<PagedResult<BookDto>>.SuccessResult(pagedResult, "User favorites retrieved successfully");
    }
}
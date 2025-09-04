# Task 006: User Profile & Favorites Management

## Objective
Implement user profile management and favorites system allowing users to mark/unmark books and view their reading statistics.

## Prerequisites
- Task 005 completed
- Reviews and rating system working
- Authentication system in place

## Tasks

### 6.1 Create User Profile DTOs

#### ReadCircle.Core/DTOs/Users/UserProfileDto.cs
```csharp
namespace ReadCircle.Core.DTOs.Users;

public class UserProfileDto
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public UserStatsDto Stats { get; set; } = new();
}

public class UserStatsDto
{
    public int TotalReviews { get; set; }
    public int TotalFavorites { get; set; }
    public decimal AverageRating { get; set; }
    public Dictionary<string, int> GenreDistribution { get; set; } = new();
    public List<string> TopGenres { get; set; } = new();
    public int ReviewsThisMonth { get; set; }
    public int ReviewsThisYear { get; set; }
}
```

#### ReadCircle.Core/DTOs/Users/UpdateProfileRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Users;

public class UpdateProfileRequest
{
    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;
}
```

#### ReadCircle.Core/DTOs/Users/ChangePasswordRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Users;

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;
    
    [Required]
    [MinLength(8)]
    [MaxLength(100)]
    public string NewPassword { get; set; } = string.Empty;
    
    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
```

### 6.2 Create Favorites DTOs

#### ReadCircle.Core/DTOs/Favorites/FavoriteBookDto.cs
```csharp
using ReadCircle.Core.DTOs.Books;

namespace ReadCircle.Core.DTOs.Favorites;

public class FavoriteBookDto : BookDto
{
    public DateTime FavoritedAt { get; set; }
    public bool HasUserReview { get; set; }
    public int? UserRating { get; set; }
}
```

#### ReadCircle.Core/DTOs/Favorites/FavoritesRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Favorites;

public class FavoritesRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than 0")]
    public int Page { get; set; } = 1;
    
    [Range(1, 50, ErrorMessage = "Page size must be between 1 and 50")]
    public int PageSize { get; set; } = 20;
    
    public string[]? Genres { get; set; }
    
    public FavoritesSortBy SortBy { get; set; } = FavoritesSortBy.FavoritedAt;
    
    public SortDirection SortDirection { get; set; } = SortDirection.Descending;
}

public enum FavoritesSortBy
{
    FavoritedAt,
    Title,
    Author,
    Rating,
    PublishedYear
}

public enum SortDirection
{
    Ascending,
    Descending
}
```

### 6.3 Create User Repository Interface and Implementation

#### ReadCircle.Core/Interfaces/Repositories/IUserRepository.cs
```csharp
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Favorites;
using ReadCircle.Core.DTOs.Users;
using ReadCircle.Core.Entities;

namespace ReadCircle.Core.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetUserByIdAsync(Guid userId);
    Task<User?> GetUserByEmailAsync(string email);
    Task<User> UpdateUserAsync(User user);
    Task<UserStatsDto> GetUserStatsAsync(Guid userId);
    Task<PaginatedResponse<UserFavorite>> GetUserFavoritesAsync(Guid userId, FavoritesRequest request);
    Task<bool> AddToFavoritesAsync(Guid userId, Guid bookId);
    Task<bool> RemoveFromFavoritesAsync(Guid userId, Guid bookId);
    Task<bool> IsBookFavoriteAsync(Guid userId, Guid bookId);
    Task<List<string>> GetUserFavoriteGenresAsync(Guid userId);
}
```

#### ReadCircle.Infrastructure/Repositories/UserRepository.cs
```csharp
using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Favorites;
using ReadCircle.Core.DTOs.Users;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ReadCircleDbContext _context;
    
    public UserRepository(ReadCircleDbContext context)
    {
        _context = context;
    }
    
    public async Task<User?> GetUserByIdAsync(Guid userId)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);
    }
    
    public async Task<User?> GetUserByEmailAsync(string email)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);
    }
    
    public async Task<User> UpdateUserAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
        return user;
    }
    
    public async Task<UserStatsDto> GetUserStatsAsync(Guid userId)
    {
        var reviews = await _context.Reviews
            .Include(r => r.Book)
            .Where(r => r.UserId == userId && r.DeletedAt == null)
            .ToListAsync();
        
        var favorites = await _context.UserFavorites
            .Where(uf => uf.UserId == userId)
            .CountAsync();
        
        var now = DateTime.UtcNow;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);
        var startOfYear = new DateTime(now.Year, 1, 1);
        
        var reviewsThisMonth = reviews.Count(r => r.CreatedAt >= startOfMonth);
        var reviewsThisYear = reviews.Count(r => r.CreatedAt >= startOfYear);
        
        var genreDistribution = new Dictionary<string, int>();
        var allGenres = reviews.SelectMany(r => r.Book.Genres).ToList();
        
        foreach (var genre in allGenres)
        {
            genreDistribution[genre] = genreDistribution.GetValueOrDefault(genre, 0) + 1;
        }
        
        var topGenres = genreDistribution
            .OrderByDescending(kvp => kvp.Value)
            .Take(5)
            .Select(kvp => kvp.Key)
            .ToList();
        
        return new UserStatsDto
        {
            TotalReviews = reviews.Count,
            TotalFavorites = favorites,
            AverageRating = reviews.Any() ? Math.Round((decimal)reviews.Average(r => r.Rating), 1) : 0,
            GenreDistribution = genreDistribution,
            TopGenres = topGenres,
            ReviewsThisMonth = reviewsThisMonth,
            ReviewsThisYear = reviewsThisYear
        };
    }
    
    public async Task<PaginatedResponse<UserFavorite>> GetUserFavoritesAsync(Guid userId, FavoritesRequest request)
    {
        var query = _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => uf.UserId == userId);
        
        // Apply genre filter
        if (request.Genres != null && request.Genres.Length > 0)
        {
            query = query.Where(uf => request.Genres.Any(g => uf.Book.Genres.Contains(g)));
        }
        
        // Apply sorting
        query = request.SortBy switch
        {
            FavoritesSortBy.FavoritedAt => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(uf => uf.CreatedAt)
                : query.OrderByDescending(uf => uf.CreatedAt),
            FavoritesSortBy.Title => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(uf => uf.Book.Title)
                : query.OrderByDescending(uf => uf.Book.Title),
            FavoritesSortBy.Author => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(uf => uf.Book.Author)
                : query.OrderByDescending(uf => uf.Book.Author),
            FavoritesSortBy.Rating => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(uf => uf.Book.AverageRating)
                : query.OrderByDescending(uf => uf.Book.AverageRating),
            FavoritesSortBy.PublishedYear => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(uf => uf.Book.PublishedYear)
                : query.OrderByDescending(uf => uf.Book.PublishedYear),
            _ => query.OrderByDescending(uf => uf.CreatedAt)
        };
        
        // Get total count
        var totalCount = await query.CountAsync();
        
        // Apply pagination
        var favorites = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();
        
        return PaginatedResponse<UserFavorite>.Create(favorites, request.Page, request.PageSize, totalCount);
    }
    
    public async Task<bool> AddToFavoritesAsync(Guid userId, Guid bookId)
    {
        // Check if already favorite
        var exists = await _context.UserFavorites
            .AnyAsync(uf => uf.UserId == userId && uf.BookId == bookId);
        
        if (exists)
        {
            return false; // Already in favorites
        }
        
        // Check if book exists
        var bookExists = await _context.Books.AnyAsync(b => b.BookId == bookId);
        if (!bookExists)
        {
            return false; // Book doesn't exist
        }
        
        var favorite = new UserFavorite
        {
            UserId = userId,
            BookId = bookId
        };
        
        _context.UserFavorites.Add(favorite);
        await _context.SaveChangesAsync();
        return true;
    }
    
    public async Task<bool> RemoveFromFavoritesAsync(Guid userId, Guid bookId)
    {
        var favorite = await _context.UserFavorites
            .FirstOrDefaultAsync(uf => uf.UserId == userId && uf.BookId == bookId);
        
        if (favorite == null)
        {
            return false; // Not in favorites
        }
        
        _context.UserFavorites.Remove(favorite);
        await _context.SaveChangesAsync();
        return true;
    }
    
    public async Task<bool> IsBookFavoriteAsync(Guid userId, Guid bookId)
    {
        return await _context.UserFavorites
            .AnyAsync(uf => uf.UserId == userId && uf.BookId == bookId);
    }
    
    public async Task<List<string>> GetUserFavoriteGenresAsync(Guid userId)
    {
        var genres = await _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => uf.UserId == userId)
            .SelectMany(uf => uf.Book.Genres)
            .GroupBy(g => g)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .ToListAsync();
        
        return genres;
    }
}
```

### 6.4 Create User Service

#### ReadCircle.Core/Interfaces/Services/IUserService.cs
```csharp
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Favorites;
using ReadCircle.Core.DTOs.Users;

namespace ReadCircle.Core.Interfaces.Services;

public interface IUserService
{
    Task<ApiResponse<UserProfileDto>> GetUserProfileAsync(Guid userId);
    Task<ApiResponse<UserProfileDto>> UpdateUserProfileAsync(Guid userId, UpdateProfileRequest request);
    Task<ApiResponse<object>> ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
    Task<PaginatedResponse<FavoriteBookDto>> GetUserFavoritesAsync(Guid userId, FavoritesRequest request);
    Task<ApiResponse<object>> AddToFavoritesAsync(Guid userId, Guid bookId);
    Task<ApiResponse<object>> RemoveFromFavoritesAsync(Guid userId, Guid bookId);
    Task<ApiResponse<bool>> IsBookFavoriteAsync(Guid userId, Guid bookId);
}
```

#### ReadCircle.Infrastructure/Services/UserService.cs
```csharp
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Favorites;
using ReadCircle.Core.DTOs.Users;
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
}
```

### 6.5 Create Users Controller

#### ReadCircle.Api/Controllers/UsersController.cs
```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Favorites;
using ReadCircle.Core.DTOs.Users;
using ReadCircle.Core.Interfaces.Services;
using System.Security.Claims;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    
    public UsersController(IUserService userService)
    {
        _userService = userService;
    }
    
    /// <summary>
    /// Get current user profile with statistics
    /// </summary>
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.GetUserProfileAsync(userId.Value);
        
        if (!result.Success)
        {
            return NotFound(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Update current user profile
    /// </summary>
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.UpdateUserProfileAsync(userId.Value, request);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Change user password
    /// </summary>
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.ChangePasswordAsync(userId.Value, request);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Get user's favorite books
    /// </summary>
    [HttpGet("favorites")]
    public async Task<IActionResult> GetFavorites([FromQuery] FavoritesRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.GetUserFavoritesAsync(userId.Value, request);
        return Ok(result);
    }
    
    /// <summary>
    /// Add a book to favorites
    /// </summary>
    [HttpPost("favorites/{bookId:guid}")]
    public async Task<IActionResult> AddToFavorites(Guid bookId)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.AddToFavoritesAsync(userId.Value, bookId);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Remove a book from favorites
    /// </summary>
    [HttpDelete("favorites/{bookId:guid}")]
    public async Task<IActionResult> RemoveFromFavorites(Guid bookId)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.RemoveFromFavoritesAsync(userId.Value, bookId);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Check if a book is in user's favorites
    /// </summary>
    [HttpGet("favorites/{bookId:guid}/status")]
    public async Task<IActionResult> IsFavorite(Guid bookId)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _userService.IsBookFavoriteAsync(userId.Value, bookId);
        return Ok(result);
    }
    
    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
```

### 6.6 Update Book Detail Service to Include Favorite Status

#### Update ReadCircle.Infrastructure/Services/BookService.cs
```csharp
// Update GetBookByIdAsync method to use the new IsBookFavoriteAsync method from BookRepository
// This is already implemented in the previous task, but ensure it's working correctly
```

### 6.7 Create User Statistics Dashboard Endpoint

#### Add to UsersController.cs
```csharp
/// <summary>
/// Get detailed user statistics for dashboard
/// </summary>
[HttpGet("stats")]
public async Task<IActionResult> GetUserStats()
{
    var userId = GetCurrentUserId();
    if (userId == null)
    {
        return Unauthorized();
    }
    
    var profileResult = await _userService.GetUserProfileAsync(userId.Value);
    
    if (!profileResult.Success)
    {
        return NotFound(profileResult);
    }
    
    return Ok(ApiResponse<UserStatsDto>.SuccessResult(
        profileResult.Data!.Stats, 
        "User statistics retrieved successfully"
    ));
}
```

### 6.8 Register Services and Update Configuration

#### Update ReadCircle.Api/Extensions/ServiceCollectionExtensions.cs
```csharp
// Add to AddInfrastructureServices method:
services.AddScoped<IUserRepository, UserRepository>();
services.AddScoped<IUserService, UserService>();
```

### 6.9 Add User Activity Tracking (Optional Enhancement)

#### ReadCircle.Core/Entities/UserActivity.cs
```csharp
namespace ReadCircle.Core.Entities;

public class UserActivity
{
    public Guid ActivityId { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string ActivityType { get; set; } = string.Empty; // "review_created", "book_favorited", etc.
    public Guid? BookId { get; set; }
    public Guid? ReviewId { get; set; }
    public string? Details { get; set; } // JSON data for additional info
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Book? Book { get; set; }
    public virtual Review? Review { get; set; }
}
```

### 6.10 Create Activity Tracking Service (Optional)

#### ReadCircle.Infrastructure/Services/ActivityTrackingService.cs
```csharp
using ReadCircle.Core.Entities;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Services;

public class ActivityTrackingService
{
    private readonly ReadCircleDbContext _context;
    
    public ActivityTrackingService(ReadCircleDbContext context)
    {
        _context = context;
    }
    
    public async Task TrackActivityAsync(Guid userId, string activityType, Guid? bookId = null, Guid? reviewId = null, string? details = null)
    {
        var activity = new UserActivity
        {
            UserId = userId,
            ActivityType = activityType,
            BookId = bookId,
            ReviewId = reviewId,
            Details = details
        };
        
        _context.UserActivities.Add(activity);
        await _context.SaveChangesAsync();
    }
}
```

## Acceptance Criteria
- [ ] User profile endpoint returning comprehensive user information
- [ ] Profile update functionality working with email uniqueness validation
- [ ] Password change functionality with current password verification
- [ ] Favorites system allowing add/remove operations
- [ ] Favorites listing with pagination and filtering
- [ ] User statistics calculation showing reading habits
- [ ] Genre distribution and top genres analysis
- [ ] Monthly and yearly review tracking
- [ ] Favorite status checking for individual books
- [ ] All endpoints properly secured with authentication
- [ ] Validation filters preventing invalid operations

## Next Task
Task 007: Caching Implementation with Redis

## Estimated Time
3-4 hours
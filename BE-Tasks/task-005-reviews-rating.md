# Task 005: Reviews & Rating System Implementation

## Objective
Implement CRUD operations for reviews, automatic rating aggregation, and review management with user ownership validation.

## Prerequisites
- Task 004 completed
- Book management system working
- Authentication system in place

## Tasks

### 5.1 Create Review DTOs and Models

#### ReadCircle.Core/DTOs/Reviews/ReviewDto.cs
```csharp
namespace ReadCircle.Core.DTOs.Reviews;

public class ReviewDto
{
    public Guid ReviewId { get; set; }
    public Guid BookId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public int Rating { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    // Book information for user's reviews list
    public string? BookTitle { get; set; }
    public string? BookAuthor { get; set; }
    public string? BookCoverImageUrl { get; set; }
}
```

#### ReadCircle.Core/DTOs/Reviews/CreateReviewRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Reviews;

public class CreateReviewRequest
{
    [Required]
    public Guid BookId { get; set; }
    
    [Required]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Review text must be between 10 and 2000 characters")]
    public string Text { get; set; } = string.Empty;
    
    [Required]
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
    public int Rating { get; set; }
}
```

#### ReadCircle.Core/DTOs/Reviews/UpdateReviewRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Reviews;

public class UpdateReviewRequest
{
    [Required]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Review text must be between 10 and 2000 characters")]
    public string Text { get; set; } = string.Empty;
    
    [Required]
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
    public int Rating { get; set; }
}
```

#### ReadCircle.Core/DTOs/Reviews/ReviewSearchRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Reviews;

public class ReviewSearchRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than 0")]
    public int Page { get; set; } = 1;
    
    [Range(1, 50, ErrorMessage = "Page size must be between 1 and 50")]
    public int PageSize { get; set; } = 20;
    
    public Guid? BookId { get; set; }
    
    public Guid? UserId { get; set; }
    
    public int? MinRating { get; set; }
    
    public int? MaxRating { get; set; }
    
    public ReviewSortBy SortBy { get; set; } = ReviewSortBy.CreatedAt;
    
    public SortDirection SortDirection { get; set; } = SortDirection.Descending;
}

public enum ReviewSortBy
{
    CreatedAt,
    Rating,
    UpdatedAt
}

public enum SortDirection
{
    Ascending,
    Descending
}
```

### 5.2 Create Review Repository Interface and Implementation

#### ReadCircle.Core/Interfaces/Repositories/IReviewRepository.cs
```csharp
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.Entities;

namespace ReadCircle.Core.Interfaces.Repositories;

public interface IReviewRepository
{
    Task<PaginatedResponse<Review>> GetReviewsAsync(ReviewSearchRequest request);
    Task<Review?> GetReviewByIdAsync(Guid reviewId);
    Task<Review?> GetUserReviewForBookAsync(Guid userId, Guid bookId);
    Task<Review> CreateReviewAsync(Review review);
    Task<Review> UpdateReviewAsync(Review review);
    Task DeleteReviewAsync(Guid reviewId);
    Task<bool> UserOwnsReviewAsync(Guid reviewId, Guid userId);
    Task<List<Review>> GetUserReviewsAsync(Guid userId);
    Task<int> GetTotalReviewsCountAsync();
    Task<double> GetAverageRatingAsync();
}
```

#### ReadCircle.Infrastructure/Repositories/ReviewRepository.cs
```csharp
using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly ReadCircleDbContext _context;
    
    public ReviewRepository(ReadCircleDbContext context)
    {
        _context = context;
    }
    
    public async Task<PaginatedResponse<Review>> GetReviewsAsync(ReviewSearchRequest request)
    {
        var query = _context.Reviews
            .Include(r => r.User)
            .Include(r => r.Book)
            .Where(r => r.DeletedAt == null);
        
        // Apply filters
        if (request.BookId.HasValue)
        {
            query = query.Where(r => r.BookId == request.BookId.Value);
        }
        
        if (request.UserId.HasValue)
        {
            query = query.Where(r => r.UserId == request.UserId.Value);
        }
        
        if (request.MinRating.HasValue)
        {
            query = query.Where(r => r.Rating >= request.MinRating.Value);
        }
        
        if (request.MaxRating.HasValue)
        {
            query = query.Where(r => r.Rating <= request.MaxRating.Value);
        }
        
        // Apply sorting
        query = request.SortBy switch
        {
            ReviewSortBy.CreatedAt => request.SortDirection == SortDirection.Ascending 
                ? query.OrderBy(r => r.CreatedAt) 
                : query.OrderByDescending(r => r.CreatedAt),
            ReviewSortBy.Rating => request.SortDirection == SortDirection.Ascending 
                ? query.OrderBy(r => r.Rating) 
                : query.OrderByDescending(r => r.Rating),
            ReviewSortBy.UpdatedAt => request.SortDirection == SortDirection.Ascending 
                ? query.OrderBy(r => r.UpdatedAt) 
                : query.OrderByDescending(r => r.UpdatedAt),
            _ => query.OrderByDescending(r => r.CreatedAt)
        };
        
        // Get total count
        var totalCount = await query.CountAsync();
        
        // Apply pagination
        var reviews = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();
        
        return PaginatedResponse<Review>.Create(reviews, request.Page, request.PageSize, totalCount);
    }
    
    public async Task<Review?> GetReviewByIdAsync(Guid reviewId)
    {
        return await _context.Reviews
            .Include(r => r.User)
            .Include(r => r.Book)
            .FirstOrDefaultAsync(r => r.ReviewId == reviewId && r.DeletedAt == null);
    }
    
    public async Task<Review?> GetUserReviewForBookAsync(Guid userId, Guid bookId)
    {
        return await _context.Reviews
            .Include(r => r.User)
            .Include(r => r.Book)
            .FirstOrDefaultAsync(r => r.UserId == userId && r.BookId == bookId && r.DeletedAt == null);
    }
    
    public async Task<Review> CreateReviewAsync(Review review)
    {
        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();
        
        // Load navigation properties
        await _context.Entry(review)
            .Reference(r => r.User)
            .LoadAsync();
        await _context.Entry(review)
            .Reference(r => r.Book)
            .LoadAsync();
        
        return review;
    }
    
    public async Task<Review> UpdateReviewAsync(Review review)
    {
        _context.Reviews.Update(review);
        await _context.SaveChangesAsync();
        
        // Load navigation properties
        await _context.Entry(review)
            .Reference(r => r.User)
            .LoadAsync();
        await _context.Entry(review)
            .Reference(r => r.Book)
            .LoadAsync();
        
        return review;
    }
    
    public async Task DeleteReviewAsync(Guid reviewId)
    {
        var review = await _context.Reviews.FindAsync(reviewId);
        if (review != null)
        {
            review.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }
    
    public async Task<bool> UserOwnsReviewAsync(Guid reviewId, Guid userId)
    {
        return await _context.Reviews
            .AnyAsync(r => r.ReviewId == reviewId && r.UserId == userId && r.DeletedAt == null);
    }
    
    public async Task<List<Review>> GetUserReviewsAsync(Guid userId)
    {
        return await _context.Reviews
            .Include(r => r.Book)
            .Where(r => r.UserId == userId && r.DeletedAt == null)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }
    
    public async Task<int> GetTotalReviewsCountAsync()
    {
        return await _context.Reviews
            .CountAsync(r => r.DeletedAt == null);
    }
    
    public async Task<double> GetAverageRatingAsync()
    {
        var reviews = await _context.Reviews
            .Where(r => r.DeletedAt == null)
            .ToListAsync();
        
        return reviews.Any() ? reviews.Average(r => r.Rating) : 0;
    }
}
```

### 5.3 Create Review Service

#### ReadCircle.Core/Interfaces/Services/IReviewService.cs
```csharp
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Reviews;

namespace ReadCircle.Core.Interfaces.Services;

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
```

#### ReadCircle.Infrastructure/Services/ReviewService.cs
```csharp
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepository;
    private readonly IBookRepository _bookRepository;
    
    public ReviewService(IReviewRepository reviewRepository, IBookRepository bookRepository)
    {
        _reviewRepository = reviewRepository;
        _bookRepository = bookRepository;
    }
    
    public async Task<PaginatedResponse<ReviewDto>> GetReviewsAsync(ReviewSearchRequest request)
    {
        var result = await _reviewRepository.GetReviewsAsync(request);
        
        var reviewDtos = result.Data!.Select(review => MapToDto(review)).ToList();
        
        return PaginatedResponse<ReviewDto>.Create(
            reviewDtos,
            result.Page,
            result.PageSize,
            result.TotalCount,
            "Reviews retrieved successfully"
        );
    }
    
    public async Task<ApiResponse<ReviewDto>> GetReviewByIdAsync(Guid reviewId)
    {
        var review = await _reviewRepository.GetReviewByIdAsync(reviewId);
        
        if (review == null)
        {
            return ApiResponse<ReviewDto>.ErrorResult("Review not found");
        }
        
        var reviewDto = MapToDto(review);
        return ApiResponse<ReviewDto>.SuccessResult(reviewDto, "Review retrieved successfully");
    }
    
    public async Task<ApiResponse<ReviewDto>> CreateReviewAsync(CreateReviewRequest request, Guid userId)
    {
        // Check if book exists
        var book = await _bookRepository.GetBookByIdAsync(request.BookId);
        if (book == null)
        {
            return ApiResponse<ReviewDto>.ErrorResult("Book not found");
        }
        
        // Check if user already has a review for this book
        var existingReview = await _reviewRepository.GetUserReviewForBookAsync(userId, request.BookId);
        if (existingReview != null)
        {
            return ApiResponse<ReviewDto>.ErrorResult("You have already reviewed this book");
        }
        
        // Create new review
        var review = new Review
        {
            BookId = request.BookId,
            UserId = userId,
            Text = request.Text,
            Rating = request.Rating
        };
        
        var createdReview = await _reviewRepository.CreateReviewAsync(review);
        
        // Update book's average rating
        await _bookRepository.UpdateBookRatingAsync(request.BookId);
        
        var reviewDto = MapToDto(createdReview);
        return ApiResponse<ReviewDto>.SuccessResult(reviewDto, "Review created successfully");
    }
    
    public async Task<ApiResponse<ReviewDto>> UpdateReviewAsync(Guid reviewId, UpdateReviewRequest request, Guid userId)
    {
        // Check if review exists and user owns it
        var review = await _reviewRepository.GetReviewByIdAsync(reviewId);
        if (review == null)
        {
            return ApiResponse<ReviewDto>.ErrorResult("Review not found");
        }
        
        if (review.UserId != userId)
        {
            return ApiResponse<ReviewDto>.ErrorResult("You can only edit your own reviews");
        }
        
        // Update review
        review.Text = request.Text;
        review.Rating = request.Rating;
        review.UpdatedAt = DateTime.UtcNow;
        
        var updatedReview = await _reviewRepository.UpdateReviewAsync(review);
        
        // Update book's average rating
        await _bookRepository.UpdateBookRatingAsync(review.BookId);
        
        var reviewDto = MapToDto(updatedReview);
        return ApiResponse<ReviewDto>.SuccessResult(reviewDto, "Review updated successfully");
    }
    
    public async Task<ApiResponse<object>> DeleteReviewAsync(Guid reviewId, Guid userId)
    {
        // Check if review exists and user owns it
        var review = await _reviewRepository.GetReviewByIdAsync(reviewId);
        if (review == null)
        {
            return ApiResponse<object>.ErrorResult("Review not found");
        }
        
        if (review.UserId != userId)
        {
            return ApiResponse<object>.ErrorResult("You can only delete your own reviews");
        }
        
        var bookId = review.BookId;
        
        // Delete review (soft delete)
        await _reviewRepository.DeleteReviewAsync(reviewId);
        
        // Update book's average rating
        await _bookRepository.UpdateBookRatingAsync(bookId);
        
        return ApiResponse<object>.SuccessResult(null, "Review deleted successfully");
    }
    
    public async Task<ApiResponse<List<ReviewDto>>> GetUserReviewsAsync(Guid userId)
    {
        var reviews = await _reviewRepository.GetUserReviewsAsync(userId);
        
        var reviewDtos = reviews.Select(review => MapToDto(review, includeBookInfo: true)).ToList();
        
        return ApiResponse<List<ReviewDto>>.SuccessResult(reviewDtos, "User reviews retrieved successfully");
    }
    
    public async Task<ApiResponse<ReviewDto>> GetUserReviewForBookAsync(Guid userId, Guid bookId)
    {
        var review = await _reviewRepository.GetUserReviewForBookAsync(userId, bookId);
        
        if (review == null)
        {
            return ApiResponse<ReviewDto>.ErrorResult("Review not found");
        }
        
        var reviewDto = MapToDto(review);
        return ApiResponse<ReviewDto>.SuccessResult(reviewDto, "User review for book retrieved successfully");
    }
    
    private static ReviewDto MapToDto(Review review, bool includeBookInfo = false)
    {
        var dto = new ReviewDto
        {
            ReviewId = review.ReviewId,
            BookId = review.BookId,
            UserId = review.UserId,
            UserName = review.User.Name,
            Text = review.Text,
            Rating = review.Rating,
            CreatedAt = review.CreatedAt,
            UpdatedAt = review.UpdatedAt
        };
        
        if (includeBookInfo && review.Book != null)
        {
            dto.BookTitle = review.Book.Title;
            dto.BookAuthor = review.Book.Author;
            dto.BookCoverImageUrl = review.Book.CoverImageUrl;
        }
        
        return dto;
    }
}
```

### 5.4 Create Reviews Controller

#### ReadCircle.Api/Controllers/ReviewsController.cs
```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.Interfaces.Services;
using System.Security.Claims;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;
    
    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }
    
    /// <summary>
    /// Get paginated list of reviews with filtering
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetReviews([FromQuery] ReviewSearchRequest request)
    {
        var result = await _reviewService.GetReviewsAsync(request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get specific review by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetReview(Guid id)
    {
        var result = await _reviewService.GetReviewByIdAsync(id);
        
        if (!result.Success)
        {
            return NotFound(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Create a new review
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateReview([FromBody] CreateReviewRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _reviewService.CreateReviewAsync(request, userId.Value);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return CreatedAtAction(nameof(GetReview), new { id = result.Data!.ReviewId }, result);
    }
    
    /// <summary>
    /// Update an existing review
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateReview(Guid id, [FromBody] UpdateReviewRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _reviewService.UpdateReviewAsync(id, request, userId.Value);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Delete a review
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteReview(Guid id)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _reviewService.DeleteReviewAsync(id, userId.Value);
        
        if (!result.Success)
        {
            return BadRequest(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Get current user's reviews
    /// </summary>
    [HttpGet("my-reviews")]
    public async Task<IActionResult> GetMyReviews()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _reviewService.GetUserReviewsAsync(userId.Value);
        return Ok(result);
    }
    
    /// <summary>
    /// Get current user's review for a specific book
    /// </summary>
    [HttpGet("book/{bookId:guid}/my-review")]
    public async Task<IActionResult> GetMyReviewForBook(Guid bookId)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        
        var result = await _reviewService.GetUserReviewForBookAsync(userId.Value, bookId);
        
        if (!result.Success)
        {
            return NotFound(result);
        }
        
        return Ok(result);
    }
    
    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
```

### 5.5 Update Books Controller to Include Reviews

#### Update ReadCircle.Api/Controllers/BooksController.cs
```csharp
// Add new endpoint to get reviews for a specific book

/// <summary>
/// Get reviews for a specific book
/// </summary>
[HttpGet("{id:guid}/reviews")]
public async Task<IActionResult> GetBookReviews(Guid id, [FromQuery] ReviewSearchRequest request)
{
    request.BookId = id;
    
    var reviewService = HttpContext.RequestServices.GetRequiredService<IReviewService>();
    var result = await reviewService.GetReviewsAsync(request);
    
    return Ok(result);
}
```

### 5.6 Create Rating Aggregation Background Service

#### ReadCircle.Infrastructure/Services/RatingAggregationService.cs
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Services;

public class RatingAggregationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RatingAggregationService> _logger;
    
    public RatingAggregationService(IServiceProvider serviceProvider, ILogger<RatingAggregationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await UpdateAllBookRatings();
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken); // Run every hour
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating book ratings");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // Wait 5 minutes before retry
            }
        }
    }
    
    private async Task UpdateAllBookRatings()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReadCircleDbContext>();
        
        var books = await context.Books.ToListAsync();
        
        foreach (var book in books)
        {
            var reviews = await context.Reviews
                .Where(r => r.BookId == book.BookId && r.DeletedAt == null)
                .ToListAsync();
            
            if (reviews.Any())
            {
                var newAverageRating = Math.Round((decimal)reviews.Average(r => r.Rating), 1);
                var newTotalReviews = reviews.Count;
                
                if (book.AverageRating != newAverageRating || book.TotalReviews != newTotalReviews)
                {
                    book.AverageRating = newAverageRating;
                    book.TotalReviews = newTotalReviews;
                    book.UpdatedAt = DateTime.UtcNow;
                }
            }
            else if (book.AverageRating != 0 || book.TotalReviews != 0)
            {
                book.AverageRating = 0;
                book.TotalReviews = 0;
                book.UpdatedAt = DateTime.UtcNow;
            }
        }
        
        var changes = await context.SaveChangesAsync();
        if (changes > 0)
        {
            _logger.LogInformation("Updated ratings for {changes} books", changes);
        }
    }
}
```

### 5.7 Add Validation Action Filter

#### ReadCircle.Api/Filters/ValidationActionFilter.cs
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using ReadCircle.Core.DTOs.Common;

namespace ReadCircle.Api.Filters;

public class ValidationActionFilter : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var errors = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            
            var response = new ApiResponse<object>
            {
                Success = false,
                Errors = errors,
                Message = "Validation failed"
            };
            
            context.Result = new BadRequestObjectResult(response);
        }
    }
}
```

### 5.8 Register Services and Update Configuration

#### Update ReadCircle.Api/Extensions/ServiceCollectionExtensions.cs
```csharp
// Add to AddInfrastructureServices method:
services.AddScoped<IReviewRepository, ReviewRepository>();
services.AddScoped<IReviewService, ReviewService>();
services.AddHostedService<RatingAggregationService>();

// Add to AddApplicationServices method:
services.AddScoped<ValidationActionFilter>();
```

#### Update Controllers to use Validation Filter
```csharp
// Add to controller classes:
[ServiceFilter(typeof(ValidationActionFilter))]
```

## Acceptance Criteria
- [ ] Review CRUD operations working correctly
- [ ] User ownership validation preventing unauthorized edits/deletes
- [ ] One review per user per book constraint enforced
- [ ] Automatic rating aggregation updating book averages
- [ ] Review filtering and pagination working
- [ ] Soft delete implementation for reviews
- [ ] Background service for rating recalculation
- [ ] Validation filters preventing invalid data
- [ ] User's reviews list showing book information
- [ ] Book reviews endpoint returning paginated results

## Next Task
Task 006: User Profile & Favorites Management

## Estimated Time
4-5 hours
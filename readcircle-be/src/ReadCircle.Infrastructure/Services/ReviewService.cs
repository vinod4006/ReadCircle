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
            UpdatedAt = review.UpdatedAt,
            
            // Legacy compatibility
            Id = review.ReviewId,
            Content = review.Text,
            Username = review.User.Name,
            IsPublic = true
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
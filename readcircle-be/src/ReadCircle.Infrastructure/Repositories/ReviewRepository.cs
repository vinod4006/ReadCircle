using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class ReviewRepository : GenericRepository<Review>, IReviewRepository
{
    public ReviewRepository(ReadCircleDbContext context) : base(context)
    {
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
    
    // Legacy methods for backward compatibility
    public async Task<IEnumerable<Review>> GetReviewsByBookAsync(Guid bookId, int page, int pageSize)
    {
        return await _context.Reviews
            .Include(r => r.User)
            .Where(r => r.BookId == bookId && r.DeletedAt == null)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<Review>> GetReviewsByUserAsync(Guid userId, int page, int pageSize)
    {
        return await _context.Reviews
            .Include(r => r.Book)
            .Where(r => r.UserId == userId && r.DeletedAt == null)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<decimal?> GetAverageRatingForBookAsync(Guid bookId)
    {
        var reviews = await _context.Reviews
            .Where(r => r.BookId == bookId && r.DeletedAt == null)
            .ToListAsync();

        return reviews.Any() ? (decimal)reviews.Average(r => r.Rating) : null;
    }

    public async Task<int> GetReviewCountForBookAsync(Guid bookId)
    {
        return await _context.Reviews.CountAsync(r => r.BookId == bookId && r.DeletedAt == null);
    }
}
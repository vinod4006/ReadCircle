using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class BookService : IBookService
{
    private readonly IBookRepository _bookRepository;
    
    public BookService(IBookRepository bookRepository)
    {
        _bookRepository = bookRepository;
    }
    
    public async Task<PaginatedResponse<BookDto>> GetBooksAsync(BookSearchRequest request)
    {
        var result = await _bookRepository.GetBooksAsync(request);
        
        var bookDtos = result.Data!.Select(book => new BookDto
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
            CreatedAt = book.CreatedAt
        }).ToList();
        
        return PaginatedResponse<BookDto>.Create(
            bookDtos, 
            result.Page, 
            result.PageSize, 
            result.TotalCount,
            "Books retrieved successfully"
        );
    }
    
    public async Task<ApiResponse<BookDetailDto>> GetBookByIdAsync(Guid bookId, Guid? userId = null)
    {
        var book = await _bookRepository.GetBookWithReviewsAsync(bookId, userId);
        
        if (book == null)
        {
            return ApiResponse<BookDetailDto>.ErrorResult("Book not found");
        }
        
        var bookDetail = new BookDetailDto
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
            RecentReviews = book.Reviews
                .Where(r => r.DeletedAt == null)
                .OrderByDescending(r => r.CreatedAt)
                .Take(10)
                .Select(r => new ReviewDto
                {
                    ReviewId = r.ReviewId,
                    BookId = r.BookId,
                    UserId = r.UserId,
                    UserName = r.User.Name,
                    Text = r.Text,
                    Rating = r.Rating,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt
                }).ToList()
        };
        
        if (userId.HasValue)
        {
            bookDetail.IsUserFavorite = await _bookRepository.IsBookFavoriteAsync(bookId, userId.Value);
            
            var userReview = book.Reviews.FirstOrDefault(r => r.UserId == userId.Value && r.DeletedAt == null);
            if (userReview != null)
            {
                bookDetail.UserReview = new ReviewDto
                {
                    ReviewId = userReview.ReviewId,
                    BookId = userReview.BookId,
                    UserId = userReview.UserId,
                    UserName = userReview.User.Name,
                    Text = userReview.Text,
                    Rating = userReview.Rating,
                    CreatedAt = userReview.CreatedAt,
                    UpdatedAt = userReview.UpdatedAt
                };
            }
        }
        
        return ApiResponse<BookDetailDto>.SuccessResult(bookDetail, "Book details retrieved successfully");
    }
    
    public async Task<ApiResponse<List<string>>> GetGenresAsync()
    {
        var genres = await _bookRepository.GetAllGenresAsync();
        return ApiResponse<List<string>>.SuccessResult(genres, "Genres retrieved successfully");
    }
    
    // Legacy methods for backward compatibility
    public async Task<ApiResponse<BookDto>> GetBookByISBNAsync(string isbn)
    {
        var book = await _bookRepository.GetByISBNAsync(isbn);
        if (book == null)
        {
            return ApiResponse<BookDto>.ErrorResult("Book not found");
        }
        
        var bookDto = new BookDto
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
            CreatedAt = book.CreatedAt
        };
        
        return ApiResponse<BookDto>.SuccessResult(bookDto, "Book retrieved successfully");
    }
    
    public async Task<ApiResponse<PagedResult<BookDto>>> SearchBooksAsync(BookSearchRequest request)
    {
        var result = await GetBooksAsync(request);
        
        var pagedResult = new PagedResult<BookDto>
        {
            Items = result.Data!,
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize
        };
        
        return ApiResponse<PagedResult<BookDto>>.SuccessResult(pagedResult, "Search completed successfully");
    }
    
    public async Task<ApiResponse<BookDto>> CreateBookAsync(CreateBookRequest request)
    {
        throw new NotImplementedException("Book creation not implemented in this task");
    }
    
    public async Task<ApiResponse<BookDto>> UpdateBookAsync(Guid id, UpdateBookRequest request)
    {
        throw new NotImplementedException("Book update not implemented in this task");
    }
    
    public async Task<ApiResponse> DeleteBookAsync(Guid id)
    {
        throw new NotImplementedException("Book deletion not implemented in this task");
    }
    
    // Legacy interface methods  
    public async Task<ApiResponse<PagedResult<BookDto>>> GetBooksAsync(int page, int pageSize)
    {
        var request = new BookSearchRequest { Page = page, PageSize = pageSize };
        return await SearchBooksAsync(request);
    }
    
    public async Task<ApiResponse<BookDto>> GetBookByIdAsync(Guid id)
    {
        var result = await GetBookByIdAsync(id, null);
        if (!result.Success)
        {
            return ApiResponse<BookDto>.ErrorResult(result.Errors, result.Message);
        }
        
        var bookDto = new BookDto
        {
            BookId = result.Data!.BookId,
            Title = result.Data.Title,
            Author = result.Data.Author,
            Description = result.Data.Description,
            CoverImageUrl = result.Data.CoverImageUrl,
            Genres = result.Data.Genres,
            PublishedYear = result.Data.PublishedYear,
            AverageRating = result.Data.AverageRating,
            TotalReviews = result.Data.TotalReviews,
            CreatedAt = result.Data.CreatedAt
        };
        
        return ApiResponse<BookDto>.SuccessResult(bookDto, result.Message);
    }
}
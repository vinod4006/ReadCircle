using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Core.Interfaces.Services;
using System.Text.Json;

namespace ReadCircle.Infrastructure.Services;

public class CachedBookService : IBookService
{
    private readonly IBookService _bookService;
    private readonly ICacheService _cacheService;
    
    public CachedBookService(IBookService bookService, ICacheService cacheService)
    {
        _bookService = bookService;
        _cacheService = cacheService;
    }
    
    public async Task<PaginatedResponse<BookDto>> GetBooksAsync(BookSearchRequest request)
    {
        var cacheKey = string.Format(CacheKeys.BookSearch, 
            GenerateSearchHash(request.Search), 
            request.Page, 
            GenerateFiltersHash(request));
        
        var cached = await _cacheService.GetAsync<PaginatedResponse<BookDto>>(cacheKey);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _bookService.GetBooksAsync(request);
        
        if (result.Success && result.Data?.Any() == true)
        {
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Short);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<BookDetailDto>> GetBookByIdAsync(Guid bookId, Guid? userId = null)
    {
        // Only cache book details without user-specific data
        var cacheKey = string.Format(CacheKeys.BookDetails, bookId);
        ApiResponse<BookDetailDto>? cached = null;
        
        if (userId == null)
        {
            cached = await _cacheService.GetAsync<ApiResponse<BookDetailDto>>(cacheKey);
            if (cached != null)
            {
                return cached;
            }
        }
        
        var result = await _bookService.GetBookByIdAsync(bookId, userId);
        
        if (result.Success && userId == null)
        {
            // Only cache non-user-specific book details
            await _cacheService.SetAsync(cacheKey, result, CacheKeys.Expiration.Medium);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<List<string>>> GetGenresAsync()
    {
        var cached = await _cacheService.GetAsync<ApiResponse<List<string>>>(CacheKeys.BookGenres);
        if (cached != null)
        {
            return cached;
        }
        
        var result = await _bookService.GetGenresAsync();
        
        if (result.Success)
        {
            await _cacheService.SetAsync(CacheKeys.BookGenres, result, CacheKeys.Expiration.VeryLong);
        }
        
        return result;
    }
    
    // Legacy methods - delegate to underlying service
    public async Task<ApiResponse<BookDto>> GetBookByISBNAsync(string isbn)
    {
        return await _bookService.GetBookByISBNAsync(isbn);
    }
    
    public async Task<ApiResponse<PagedResult<BookDto>>> SearchBooksAsync(BookSearchRequest request)
    {
        return await _bookService.SearchBooksAsync(request);
    }
    
    public async Task<ApiResponse<BookDto>> CreateBookAsync(CreateBookRequest request)
    {
        var result = await _bookService.CreateBookAsync(request);
        
        if (result.Success)
        {
            // Invalidate related caches
            await _cacheService.RemoveByPatternAsync("book:search:*");
            await _cacheService.RemoveAsync(CacheKeys.BookGenres);
        }
        
        return result;
    }
    
    public async Task<ApiResponse<BookDto>> UpdateBookAsync(Guid id, UpdateBookRequest request)
    {
        var result = await _bookService.UpdateBookAsync(id, request);
        
        if (result.Success)
        {
            // Invalidate related caches
            await _cacheService.RemoveAsync(string.Format(CacheKeys.BookDetails, id));
            await _cacheService.RemoveByPatternAsync("book:search:*");
            await _cacheService.RemoveAsync(CacheKeys.BookGenres);
        }
        
        return result;
    }
    
    public async Task<ApiResponse> DeleteBookAsync(Guid id)
    {
        var result = await _bookService.DeleteBookAsync(id);
        
        if (result.Success)
        {
            // Invalidate related caches
            await _cacheService.RemoveAsync(string.Format(CacheKeys.BookDetails, id));
            await _cacheService.RemoveByPatternAsync("book:search:*");
            await _cacheService.RemoveByPatternAsync($"book:reviews:{id}:*");
        }
        
        return result;
    }
    
    public async Task<ApiResponse<PagedResult<BookDto>>> GetBooksAsync(int page, int pageSize)
    {
        return await _bookService.GetBooksAsync(page, pageSize);
    }
    
    public async Task<ApiResponse<BookDto>> GetBookByIdAsync(Guid id)
    {
        var result = await GetBookByIdAsync(id, null);
        
        // Convert BookDetailDto to BookDto for legacy compatibility
        if (result.Success && result.Data != null)
        {
            var bookDto = new BookDto
            {
                BookId = result.Data.BookId,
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
        
        return ApiResponse<BookDto>.ErrorResult(result.Errors, result.Message);
    }
    
    private static string GenerateSearchHash(string? search)
    {
        return string.IsNullOrEmpty(search) ? "all" : search.GetHashCode().ToString();
    }
    
    private static string GenerateFiltersHash(BookSearchRequest request)
    {
        var filters = new
        {
            request.Genres,
            request.SortBy,
            request.SortDirection,
            request.MinRating,
            request.MinYear,
            request.MaxYear
        };
        
        return JsonSerializer.Serialize(filters).GetHashCode().ToString();
    }
}
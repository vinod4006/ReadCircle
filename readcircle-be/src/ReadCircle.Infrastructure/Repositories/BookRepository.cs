using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class BookRepository : GenericRepository<Book>, IBookRepository
{
    public BookRepository(ReadCircleDbContext context) : base(context)
    {
    }

    public async Task<PaginatedResponse<Book>> GetBooksAsync(BookSearchRequest request)
    {
        var query = _context.Books.AsQueryable();

        // Apply search filter - using simple LIKE search for now
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var searchTerm = request.Search.ToLower();
            query = query.Where(b =>
                b.Title.ToLower().Contains(searchTerm) ||
                b.Author.ToLower().Contains(searchTerm) ||
                (b.Description != null && b.Description.ToLower().Contains(searchTerm)));
        }

        // Apply genre filter
        if (request.Genres != null && request.Genres.Length > 0)
        {
            query = query.Where(b => request.Genres.Any(g => b.Genres.Contains(g)));
        }

        // Apply rating filter
        if (request.MinRating.HasValue)
        {
            query = query.Where(b => b.AverageRating >= request.MinRating.Value);
        }

        // Apply year filters
        if (request.MinYear.HasValue)
        {
            query = query.Where(b => b.PublishedYear >= request.MinYear.Value);
        }

        if (request.MaxYear.HasValue)
        {
            query = query.Where(b => b.PublishedYear <= request.MaxYear.Value);
        }

        // Apply sorting
        query = request.SortBy switch
        {
            BookSortBy.Title => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(b => b.Title)
                : query.OrderByDescending(b => b.Title),
            BookSortBy.Author => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(b => b.Author)
                : query.OrderByDescending(b => b.Author),
            BookSortBy.Rating => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(b => b.AverageRating).ThenBy(b => b.TotalReviews)
                : query.OrderByDescending(b => b.AverageRating).ThenByDescending(b => b.TotalReviews),
            BookSortBy.Year => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(b => b.PublishedYear)
                : query.OrderByDescending(b => b.PublishedYear),
            BookSortBy.ReviewCount => request.SortDirection == SortDirection.Ascending
                ? query.OrderBy(b => b.TotalReviews)
                : query.OrderByDescending(b => b.TotalReviews),
            BookSortBy.Relevance when !string.IsNullOrWhiteSpace(request.Search) =>
                query.OrderBy(b => b.Title), // Placeholder for relevance sorting
            _ => query.OrderBy(b => b.Title)
        };

        // Get total count
        var totalCount = await query.CountAsync();

        // Apply pagination
        var books = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        return PaginatedResponse<Book>.Create(books, request.Page, request.PageSize, totalCount);
    }

    public async Task<Book?> GetBookByIdAsync(Guid bookId)
    {
        return await _context.Books
            .FirstOrDefaultAsync(b => b.BookId == bookId);
    }

    public async Task<Book?> GetBookWithReviewsAsync(Guid bookId, Guid? userId = null)
    {
        var query = _context.Books
            .Include(b => b.Reviews.Where(r => r.DeletedAt == null).Take(10))
            .ThenInclude(r => r.User)
            .Where(b => b.BookId == bookId);

        return await query.FirstOrDefaultAsync();
    }

    public async Task<List<string>> GetAllGenresAsync()
    {
        var genres = await _context.Books
            .Where(b => b.Genres.Length > 0)
            .SelectMany(b => b.Genres)
            .Distinct()
            .OrderBy(g => g)
            .ToListAsync();

        return genres;
    }

    public async Task UpdateBookRatingAsync(Guid bookId)
    {
        var book = await _context.Books.FindAsync(bookId);
        if (book == null) return;

        var reviews = await _context.Reviews
            .Where(r => r.BookId == bookId && r.DeletedAt == null)
            .ToListAsync();

        if (reviews.Any())
        {
            book.AverageRating = Math.Round((decimal)reviews.Average(r => r.Rating), 1);
            book.TotalReviews = reviews.Count;
        }
        else
        {
            book.AverageRating = 0;
            book.TotalReviews = 0;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<bool> IsBookFavoriteAsync(Guid bookId, Guid userId)
    {
        return await _context.UserFavorites
            .AnyAsync(uf => uf.BookId == bookId && uf.UserId == userId);
    }

    // Legacy methods for backward compatibility
    public async Task<Book?> GetByISBNAsync(string isbn)
    {
        return await _context.Books
            .FirstOrDefaultAsync(b => b.ISBN == isbn);
    }

    public async Task<IEnumerable<Book>> SearchBooksAsync(string query, int page, int pageSize)
    {
        var searchTerm = query.ToLower();
        return await _context.Books
            .Where(b => b.Title.ToLower().Contains(searchTerm) ||
                       b.Author.ToLower().Contains(searchTerm))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<Book>> GetBooksByGenreAsync(string genre, int page, int pageSize)
    {
        return await _context.Books
            .Where(b => b.Genre == genre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<Book>> GetBooksByAuthorAsync(string author, int page, int pageSize)
    {
        return await _context.Books
            .Where(b => b.Author.ToLower().Contains(author.ToLower()))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task UpdateAverageRatingAsync(Guid bookId)
    {
        await UpdateBookRatingAsync(bookId);
    }
}
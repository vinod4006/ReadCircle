# Task 004: Book Management & Search Implementation

## Objective
Implement book listing, search functionality, pagination, and book details with PostgreSQL full-text search.

## Prerequisites
- Task 003 completed
- Authentication system working
- Database with search vector support

## Tasks

### 4.1 Create Book DTOs and Models

#### ReadCircle.Core/DTOs/Books/BookDto.cs
```csharp
namespace ReadCircle.Core.DTOs.Books;

public class BookDto
{
    public Guid BookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CoverImageUrl { get; set; }
    public string[] Genres { get; set; } = Array.Empty<string>();
    public int? PublishedYear { get; set; }
    public decimal AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

#### ReadCircle.Core/DTOs/Books/BookDetailDto.cs
```csharp
using ReadCircle.Core.DTOs.Reviews;

namespace ReadCircle.Core.DTOs.Books;

public class BookDetailDto : BookDto
{
    public List<ReviewDto> RecentReviews { get; set; } = new();
    public bool IsUserFavorite { get; set; }
    public ReviewDto? UserReview { get; set; }
}
```

#### ReadCircle.Core/DTOs/Books/BookSearchRequest.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Books;

public class BookSearchRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than 0")]
    public int Page { get; set; } = 1;
    
    [Range(1, 50, ErrorMessage = "Page size must be between 1 and 50")]
    public int PageSize { get; set; } = 20;
    
    public string? Search { get; set; }
    
    public string[]? Genres { get; set; }
    
    public BookSortBy SortBy { get; set; } = BookSortBy.Title;
    
    public SortDirection SortDirection { get; set; } = SortDirection.Ascending;
    
    public decimal? MinRating { get; set; }
    
    public int? MinYear { get; set; }
    
    public int? MaxYear { get; set; }
}

public enum BookSortBy
{
    Title,
    Author,
    Rating,
    Year,
    ReviewCount,
    Relevance
}

public enum SortDirection
{
    Ascending,
    Descending
}
```

#### ReadCircle.Core/DTOs/Common/PaginatedResponse.cs
```csharp
namespace ReadCircle.Core.DTOs.Common;

public class PaginatedResponse<T> : ApiResponse<List<T>>
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
    
    public static PaginatedResponse<T> Create(List<T> data, int page, int pageSize, int totalCount, string message = "")
    {
        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        
        return new PaginatedResponse<T>
        {
            Success = true,
            Data = data,
            Message = message,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1,
            Metadata = new
            {
                page,
                pageSize,
                totalCount,
                totalPages,
                hasNextPage = page < totalPages,
                hasPreviousPage = page > 1
            }
        };
    }
}
```

### 4.2 Create Book Repository Interface and Implementation

#### ReadCircle.Core/Interfaces/Repositories/IBookRepository.cs
```csharp
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Entities;

namespace ReadCircle.Core.Interfaces.Repositories;

public interface IBookRepository
{
    Task<PaginatedResponse<Book>> GetBooksAsync(BookSearchRequest request);
    Task<Book?> GetBookByIdAsync(Guid bookId);
    Task<Book?> GetBookWithReviewsAsync(Guid bookId, Guid? userId = null);
    Task<List<string>> GetAllGenresAsync();
    Task UpdateBookRatingAsync(Guid bookId);
    Task<bool> IsBookFavoriteAsync(Guid bookId, Guid userId);
}
```

#### ReadCircle.Infrastructure/Repositories/BookRepository.cs
```csharp
using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class BookRepository : IBookRepository
{
    private readonly ReadCircleDbContext _context;
    
    public BookRepository(ReadCircleDbContext context)
    {
        _context = context;
    }
    
    public async Task<PaginatedResponse<Book>> GetBooksAsync(BookSearchRequest request)
    {
        var query = _context.Books.AsQueryable();
        
        // Apply search filter
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var searchQuery = string.Join(" & ", request.Search.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            query = query.Where(b => b.SearchVector!.Matches(EF.Functions.ToTsQuery("english", searchQuery)));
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
                query.OrderByDescending(b => b.SearchVector!.Rank(EF.Functions.ToTsQuery("english", request.Search))),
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
}
```

### 4.3 Create Book Service

#### ReadCircle.Core/Interfaces/Services/IBookService.cs
```csharp
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Common;

namespace ReadCircle.Core.Interfaces.Services;

public interface IBookService
{
    Task<PaginatedResponse<BookDto>> GetBooksAsync(BookSearchRequest request);
    Task<ApiResponse<BookDetailDto>> GetBookByIdAsync(Guid bookId, Guid? userId = null);
    Task<ApiResponse<List<string>>> GetGenresAsync();
}
```

#### ReadCircle.Infrastructure/Services/BookService.cs
```csharp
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
}
```

### 4.4 Create Books Controller

#### ReadCircle.Api/Controllers/BooksController.cs
```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.Interfaces.Services;
using System.Security.Claims;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class BooksController : ControllerBase
{
    private readonly IBookService _bookService;
    
    public BooksController(IBookService bookService)
    {
        _bookService = bookService;
    }
    
    /// <summary>
    /// Get paginated list of books with search and filtering
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetBooks([FromQuery] BookSearchRequest request)
    {
        var result = await _bookService.GetBooksAsync(request);
        return Ok(result);
    }
    
    /// <summary>
    /// Get detailed information about a specific book
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetBook(Guid id)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Guid? userId = null;
        
        if (Guid.TryParse(userIdClaim, out var parsedUserId))
        {
            userId = parsedUserId;
        }
        
        var result = await _bookService.GetBookByIdAsync(id, userId);
        
        if (!result.Success)
        {
            return NotFound(result);
        }
        
        return Ok(result);
    }
    
    /// <summary>
    /// Get all available book genres
    /// </summary>
    [HttpGet("genres")]
    public async Task<IActionResult> GetGenres()
    {
        var result = await _bookService.GetGenresAsync();
        return Ok(result);
    }
}
```

### 4.5 Create Book Data Seeding Service

#### ReadCircle.Infrastructure/Services/BookSeedingService.cs
```csharp
using ReadCircle.Core.Entities;
using ReadCircle.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ReadCircle.Infrastructure.Services;

public class BookSeedingService
{
    private readonly ReadCircleDbContext _context;
    
    public BookSeedingService(ReadCircleDbContext context)
    {
        _context = context;
    }
    
    public async Task SeedBooksAsync()
    {
        if (await _context.Books.AnyAsync())
        {
            return; // Books already seeded
        }
        
        var books = new List<Book>
        {
            new Book
            {
                Title = "To Kill a Mockingbird",
                Author = "Harper Lee",
                Description = "A classic American novel about racial injustice and childhood innocence in the Deep South.",
                Genres = new[] { "Fiction", "Classic", "Drama" },
                PublishedYear = 1960,
                CoverImageUrl = "https://images.unsplash.com/photo-1544947950-fa07a98d237f?w=400"
            },
            new Book
            {
                Title = "1984",
                Author = "George Orwell",
                Description = "A dystopian social science fiction novel about totalitarian control and surveillance.",
                Genres = new[] { "Fiction", "Dystopian", "Science Fiction" },
                PublishedYear = 1949,
                CoverImageUrl = "https://images.unsplash.com/photo-1495640388908-05fa85288e61?w=400"
            },
            new Book
            {
                Title = "Pride and Prejudice",
                Author = "Jane Austen",
                Description = "A romantic novel about manners, upbringing, morality, and marriage in Georgian England.",
                Genres = new[] { "Fiction", "Romance", "Classic" },
                PublishedYear = 1813,
                CoverImageUrl = "https://images.unsplash.com/photo-1512820790803-83ca734da794?w=400"
            },
            new Book
            {
                Title = "The Great Gatsby",
                Author = "F. Scott Fitzgerald",
                Description = "A classic American novel set in the Jazz Age about the American Dream.",
                Genres = new[] { "Fiction", "Classic", "American Literature" },
                PublishedYear = 1925,
                CoverImageUrl = "https://images.unsplash.com/photo-1481627834876-b7833e8f5570?w=400"
            },
            new Book
            {
                Title = "Dune",
                Author = "Frank Herbert",
                Description = "Epic science fiction novel set in the distant future amidst a feudal interstellar society.",
                Genres = new[] { "Science Fiction", "Fantasy", "Adventure" },
                PublishedYear = 1965,
                CoverImageUrl = "https://images.unsplash.com/photo-1506905925346-21bda4d32df4?w=400"
            },
            new Book
            {
                Title = "The Hobbit",
                Author = "J.R.R. Tolkien",
                Description = "A children's fantasy novel about the adventures of hobbit Bilbo Baggins.",
                Genres = new[] { "Fantasy", "Adventure", "Children's Literature" },
                PublishedYear = 1937,
                CoverImageUrl = "https://images.unsplash.com/photo-1578662996442-48f60103fc96?w=400"
            },
            new Book
            {
                Title = "Harry Potter and the Philosopher's Stone",
                Author = "J.K. Rowling",
                Description = "The first novel in the Harry Potter series about a young wizard's adventures.",
                Genres = new[] { "Fantasy", "Young Adult", "Adventure" },
                PublishedYear = 1997,
                CoverImageUrl = "https://images.unsplash.com/photo-1621351183012-e2f9972dd9bf?w=400"
            },
            new Book
            {
                Title = "The Catcher in the Rye",
                Author = "J.D. Salinger",
                Description = "A controversial coming-of-age novel about teenage rebellion and alienation.",
                Genres = new[] { "Fiction", "Coming of Age", "Classic" },
                PublishedYear = 1951,
                CoverImageUrl = "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=400"
            },
            new Book
            {
                Title = "Lord of the Flies",
                Author = "William Golding",
                Description = "A novel about a group of British boys stranded on an uninhabited island.",
                Genres = new[] { "Fiction", "Classic", "Psychological Fiction" },
                PublishedYear = 1954,
                CoverImageUrl = "https://images.unsplash.com/photo-1519904981063-b0cf448d479e?w=400"
            },
            new Book
            {
                Title = "Brave New World",
                Author = "Aldous Huxley",
                Description = "A dystopian novel about a technologically advanced society and its social implications.",
                Genres = new[] { "Fiction", "Dystopian", "Science Fiction" },
                PublishedYear = 1932,
                CoverImageUrl = "https://images.unsplash.com/photo-1474932430478-367dbb6832c1?w=400"
            }
        };
        
        // Add more books to reach ~50-100 for better testing
        var additionalBooks = GenerateAdditionalBooks(40);
        books.AddRange(additionalBooks);
        
        await _context.Books.AddRangeAsync(books);
        await _context.SaveChangesAsync();
    }
    
    private List<Book> GenerateAdditionalBooks(int count)
    {
        var genres = new[]
        {
            "Fiction", "Non-Fiction", "Mystery", "Thriller", "Romance", "Science Fiction",
            "Fantasy", "Biography", "History", "Philosophy", "Psychology", "Self-Help",
            "Business", "Technology", "Health", "Travel", "Art", "Music", "Sports"
        };
        
        var authors = new[]
        {
            "Margaret Atwood", "Stephen King", "Agatha Christie", "Isaac Asimov",
            "Toni Morrison", "Ernest Hemingway", "Virginia Woolf", "Mark Twain",
            "Charles Dickens", "Leo Tolstoy", "Fyodor Dostoevsky", "Gabriel García Márquez",
            "Maya Angelou", "James Joyce", "Kurt Vonnegut", "Ray Bradbury"
        };
        
        var books = new List<Book>();
        var random = new Random(42); // Fixed seed for reproducible results
        
        for (int i = 0; i < count; i++)
        {
            var author = authors[random.Next(authors.Length)];
            var bookGenres = genres.OrderBy(x => random.Next()).Take(random.Next(1, 4)).ToArray();
            var year = random.Next(1900, 2024);
            
            books.Add(new Book
            {
                Title = $"Sample Book {i + 1}",
                Author = author,
                Description = $"A fascinating {bookGenres[0].ToLower()} book by {author} exploring themes of {string.Join(", ", bookGenres.Take(2).Select(g => g.ToLower()))}.",
                Genres = bookGenres,
                PublishedYear = year,
                CoverImageUrl = $"https://images.unsplash.com/photo-{1500000000000 + i}?w=400"
            });
        }
        
        return books;
    }
}
```

### 4.6 Register Services and Update Program.cs

#### Update ReadCircle.Api/Extensions/ServiceCollectionExtensions.cs
```csharp
// Add to AddInfrastructureServices method:

services.AddScoped<IBookRepository, BookRepository>();
services.AddScoped<IBookService, BookService>();
services.AddScoped<BookSeedingService>();
```

#### Update Program.cs to include book seeding
```csharp
// In the migration and seeding section:
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ReadCircleDbContext>();
    await context.Database.MigrateAsync();
    
    if (app.Environment.IsDevelopment())
    {
        var bookSeeder = scope.ServiceProvider.GetRequiredService<BookSeedingService>();
        await bookSeeder.SeedBooksAsync();
    }
}
```

### 4.7 Add Swagger Documentation

#### Update Swagger configuration in Program.cs
```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "ReadCircle API", 
        Version = "v1",
        Description = "Book Review Platform API"
    });
    
    // Add JWT authentication to Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer"
    });
    
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
```

## Acceptance Criteria
- [ ] Book listing endpoint with pagination working
- [ ] Search functionality using PostgreSQL full-text search
- [ ] Genre filtering implemented
- [ ] Rating and year filtering working
- [ ] Multiple sorting options (title, author, rating, etc.)
- [ ] Book details endpoint returning comprehensive information
- [ ] Genres endpoint returning all available genres
- [ ] Book seeding service populating database with sample data
- [ ] Search relevance ranking working correctly
- [ ] Performance optimized with proper indexing
- [ ] Swagger documentation updated with all endpoints

## Next Task
Task 005: Reviews & Rating System Implementation

## Estimated Time
4-5 hours
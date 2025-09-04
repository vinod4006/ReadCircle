using System.ComponentModel.DataAnnotations;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.DTOs.Common;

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

public class BookDetailDto : BookDto
{
    public List<ReviewDto> RecentReviews { get; set; } = new();
    public bool IsUserFavorite { get; set; }
    public ReviewDto? UserReview { get; set; }
}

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

// Legacy DTOs for backward compatibility
public class CreateBookRequest
{
    [Required]
    [StringLength(13)]
    public string ISBN { get; set; } = string.Empty;
    
    [Required]
    [StringLength(500)]
    public string Title { get; set; } = string.Empty;
    
    [Required]
    [StringLength(300)]
    public string Author { get; set; } = string.Empty;
    
    [StringLength(2000)]
    public string? Description { get; set; }
    
    [StringLength(100)]
    public string? Publisher { get; set; }
    
    public DateTime? PublishedDate { get; set; }
    
    public int? PageCount { get; set; }
    
    [StringLength(50)]
    public string? Language { get; set; }
    
    [StringLength(100)]
    public string? Genre { get; set; }
    
    public string? CoverImageUrl { get; set; }
}

public class UpdateBookRequest
{
    [StringLength(500)]
    public string? Title { get; set; }
    
    [StringLength(300)]
    public string? Author { get; set; }
    
    [StringLength(2000)]
    public string? Description { get; set; }
    
    [StringLength(100)]
    public string? Publisher { get; set; }
    
    public DateTime? PublishedDate { get; set; }
    
    public int? PageCount { get; set; }
    
    [StringLength(50)]
    public string? Language { get; set; }
    
    [StringLength(100)]
    public string? Genre { get; set; }
    
    public string? CoverImageUrl { get; set; }
}
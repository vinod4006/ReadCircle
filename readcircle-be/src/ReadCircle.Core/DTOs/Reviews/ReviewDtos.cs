using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ReadCircle.Core.DTOs.Common;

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
    
    // Legacy properties for backward compatibility
    public Guid Id { get; set; }
    public string? Content { get; set; }
    public string? Title { get; set; }
    public bool IsPublic { get; set; }
    
    [JsonPropertyName("legacyUsername")]
    public string Username { get; set; } = string.Empty;
}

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

public class UpdateReviewRequest
{
    [Required]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Review text must be between 10 and 2000 characters")]
    public string Text { get; set; } = string.Empty;
    
    [Required]
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
    public int Rating { get; set; }
    
    // Legacy properties for backward compatibility
    [StringLength(2000)]
    public string? Content { get; set; }
    
    [StringLength(200)]
    public string? Title { get; set; }
    
    public bool? IsPublic { get; set; }
}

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
    
    // Legacy properties for backward compatibility
    public bool? IsPublic { get; set; }
}

public enum ReviewSortBy
{
    CreatedAt,
    Rating,
    UpdatedAt
}
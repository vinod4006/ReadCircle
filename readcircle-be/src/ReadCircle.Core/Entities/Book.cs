using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.Entities;

public class Book
{
    // Primary key per Task 002
    public Guid BookId { get; set; } = Guid.NewGuid();

    // Backward compatibility with existing code referencing Id
    public Guid Id { get => BookId; set => BookId = value; }

    // Legacy field (kept temporarily; not in Task 002 spec but used elsewhere)
    [StringLength(13)]
    public string? ISBN { get; set; }

    [Required]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string Author { get; set; } = string.Empty;

    public string? Description { get; set; }

    [MaxLength(1000)]
    public string? CoverImageUrl { get; set; }

    // New per Task 002 (PostgreSQL array)
    public string[] Genres { get; set; } = Array.Empty<string>();

    public int? PublishedYear { get; set; }

    [Range(0, 5)]
    public decimal AverageRating { get; set; } = 0m;

    public int TotalReviews { get; set; } = 0;

    // Legacy fields retained (will be deprecated) -----------------
    [MaxLength(100)]
    public string? Publisher { get; set; }
    public DateTime? PublishedDate { get; set; }
    public int? PageCount { get; set; }
    [MaxLength(50)]
    public string? Language { get; set; }
    [MaxLength(100)]
    public string? Genre { get; set; }
    public decimal? AverageRatingLegacy { get; set; }
    public int ReviewCount { get; set; } = 0;
    // -------------------------------------------------------------

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    public virtual ICollection<UserFavorite> Favorites { get; set; } = new List<UserFavorite>();
    public virtual ICollection<Recommendation> Recommendations { get; set; } = new List<Recommendation>();
}
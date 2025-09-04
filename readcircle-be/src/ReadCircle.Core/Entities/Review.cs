using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.Entities;

public class Review
{
    public Guid ReviewId { get; set; } = Guid.NewGuid();

    [Required]
    public Guid BookId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    [Required]
    public string Text { get; set; } = string.Empty;

    [Required]
    [Range(1, 5)]
    public int Rating { get; set; }

    public DateTime? DeletedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual Book Book { get; set; } = null!;
    public virtual User User { get; set; } = null!;
}
using System.ComponentModel.DataAnnotations;
using ReadCircle.Core.Common;

namespace ReadCircle.Core.Entities;

public class Recommendation
{
    public Guid UserId { get; set; }
    public Guid BookId { get; set; }

    [Required]
    [MaxLength(50)]
    public string RecommendationType { get; set; } = string.Empty;

    [Range(0, 1)]
    public decimal Score { get; set; }

    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Book Book { get; set; } = null!;
}
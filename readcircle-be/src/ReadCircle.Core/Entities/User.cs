using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.Entities;

public class User
{
    // Primary key per Task 002
    public Guid UserId { get; set; } = Guid.NewGuid();

    // Backward compatibility (legacy code may still reference Id)
    public Guid Id { get => UserId; set => UserId = value; }

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;

    // Display name per Task 002 (replaces previous Username/FirstName/LastName usage)
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    // Legacy fields retained (will be candidates for removal later)
    [MaxLength(100)]
    public string? Username { get; set; } // optionally map to Name in services

    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MaxLength(100)]
    public string? LastName { get; set; }

    [MaxLength(500)]
    public string? Bio { get; set; }

    public string? ProfileImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastLoginAt { get; set; }
    public bool EmailConfirmed { get; set; } = false;

    // Navigation properties
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<UserFavorite> Favorites { get; set; } = new List<UserFavorite>();
    public ICollection<Recommendation> Recommendations { get; set; } = new List<Recommendation>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
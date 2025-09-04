using System.ComponentModel.DataAnnotations;
using ReadCircle.Core.DTOs.Books;

namespace ReadCircle.Core.DTOs.Common;

public class UserProfileDto
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public UserStatsDto Stats { get; set; } = new();
}

public class UserStatsDto
{
    public int TotalReviews { get; set; }
    public int TotalFavorites { get; set; }
    public decimal AverageRating { get; set; }
    public Dictionary<string, int> GenreDistribution { get; set; } = new();
    public List<string> TopGenres { get; set; } = new();
    public int ReviewsThisMonth { get; set; }
    public int ReviewsThisYear { get; set; }
}

public class UpdateProfileRequest
{
    [Required]
    [MinLength(2)]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;
    
    [Required]
    [MinLength(8)]
    [MaxLength(100)]
    public string NewPassword { get; set; } = string.Empty;
    
    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class FavoriteBookDto : BookDto
{
    public DateTime FavoritedAt { get; set; }
    public bool HasUserReview { get; set; }
    public int? UserRating { get; set; }
}

public class FavoritesRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than 0")]
    public int Page { get; set; } = 1;
    
    [Range(1, 50, ErrorMessage = "Page size must be between 1 and 50")]
    public int PageSize { get; set; } = 20;
    
    public string[]? Genres { get; set; }
    
    public FavoritesSortBy SortBy { get; set; } = FavoritesSortBy.FavoritedAt;
    
    public FavoritesSortDirection SortDirection { get; set; } = FavoritesSortDirection.Descending;
}

public enum FavoritesSortBy
{
    FavoritedAt,
    Title,
    Author,
    Rating,
    PublishedYear
}

public enum FavoritesSortDirection
{
    Ascending,
    Descending
}
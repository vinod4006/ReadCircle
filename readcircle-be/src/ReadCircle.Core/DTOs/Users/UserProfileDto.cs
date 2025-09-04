namespace ReadCircle.Core.DTOs.Users;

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
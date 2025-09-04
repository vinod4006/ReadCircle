using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Recommendations;

public class RecommendationRequest
{
    [Range(1, 50, ErrorMessage = "Count must be between 1 and 50")]
    public int Count { get; set; } = 10;
    
    public string[]? ExcludeGenres { get; set; }
    
    public string[]? IncludeGenres { get; set; }
    
    public decimal? MinRating { get; set; }
    
    public bool ExcludeAlreadyRead { get; set; } = true;
    
    public bool ExcludeFavorites { get; set; } = false;
    
    public RecommendationType Type { get; set; } = RecommendationType.Mixed;
}

public enum RecommendationType
{
    TopRated,
    Collaborative,
    ContentBased,
    LLM,
    Mixed
}
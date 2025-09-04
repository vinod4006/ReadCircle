namespace ReadCircle.Core.DTOs.Recommendations;

public class RecommendationResponse
{
    public List<RecommendationDto> Recommendations { get; set; } = new();
    public string Algorithm { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}
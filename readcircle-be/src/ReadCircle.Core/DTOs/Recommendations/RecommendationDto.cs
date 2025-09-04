using ReadCircle.Core.DTOs.Books;

namespace ReadCircle.Core.DTOs.Recommendations;

public class RecommendationDto : BookDto
{
    public string RecommendationType { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
}
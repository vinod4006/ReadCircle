namespace ReadCircle.Core.Common;

public class OpenAISettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gpt-4-turbo-preview";
    public int MaxTokens { get; set; } = 1000;
    public decimal Temperature { get; set; } = 0.7m;
    public decimal MonthlyBudget { get; set; } = 50.0m;
    public int MaxRequestsPerUser { get; set; } = 10;
    public TimeSpan RequestCooldown { get; set; } = TimeSpan.FromMinutes(5);
    public bool EnableCostTracking { get; set; } = true;
    public string Organization { get; set; } = string.Empty;
}
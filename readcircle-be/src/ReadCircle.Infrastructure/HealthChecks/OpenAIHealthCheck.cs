using Microsoft.Extensions.Diagnostics.HealthChecks;
using ReadCircle.Core.Interfaces.Infrastructure;

namespace ReadCircle.Infrastructure.HealthChecks;

public class OpenAIHealthCheck : IHealthCheck
{
    private readonly IOpenAIService _openAIService;
    
    public OpenAIHealthCheck(IOpenAIService openAIService)
    {
        _openAIService = openAIService;
    }
    
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var isWithinBudget = await _openAIService.IsWithinBudgetAsync();
            var currentUsage = await _openAIService.GetCurrentMonthUsageAsync();
            
            var data = new Dictionary<string, object>
            {
                { "currentUsage", currentUsage },
                { "withinBudget", isWithinBudget }
            };
            
            if (!isWithinBudget)
            {
                return HealthCheckResult.Degraded("OpenAI budget exceeded", data: data);
            }
            
            return HealthCheckResult.Healthy("OpenAI service is available", data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("OpenAI service check failed", ex);
        }
    }
}
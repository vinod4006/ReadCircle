using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReadCircle.Core.Interfaces.Infrastructure;

namespace ReadCircle.Infrastructure.Services;

public class OpenAIBudgetMonitorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OpenAIBudgetMonitorService> _logger;
    
    public OpenAIBudgetMonitorService(IServiceProvider serviceProvider, ILogger<OpenAIBudgetMonitorService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var openAIService = scope.ServiceProvider.GetRequiredService<IOpenAIService>();
                
                var currentUsage = await openAIService.GetCurrentMonthUsageAsync();
                var isWithinBudget = await openAIService.IsWithinBudgetAsync();
                
                _logger.LogInformation("OpenAI monthly usage: ${Usage:F2}, Within budget: {WithinBudget}", 
                    currentUsage, isWithinBudget);
                
                if (!isWithinBudget)
                {
                    _logger.LogWarning("OpenAI monthly budget exceeded! Current usage: ${Usage:F2}", currentUsage);
                }
                
                // Check every hour
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error monitoring OpenAI budget");
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
        }
    }
}
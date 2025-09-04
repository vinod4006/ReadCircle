using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.Interfaces.Services;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Services;

public class RecommendationGenerationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RecommendationGenerationService> _logger;
    
    public RecommendationGenerationService(IServiceProvider serviceProvider, ILogger<RecommendationGenerationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait for application to start
        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await GenerateRecommendationsForActiveUsers();
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken); // Run daily
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while generating recommendations");
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }
    
    private async Task GenerateRecommendationsForActiveUsers()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReadCircleDbContext>();
        var recommendationService = scope.ServiceProvider.GetRequiredService<IRecommendationService>();
        
        _logger.LogInformation("Starting recommendation generation for active users");
        
        // Get users who have been active in the last 30 days
        var activeUsers = await context.Users
            .Where(u => u.IsActive && 
                       (u.Reviews.Any(r => r.CreatedAt >= DateTime.UtcNow.AddDays(-30)) ||
                        u.Favorites.Any(f => f.CreatedAt >= DateTime.UtcNow.AddDays(-30))))
            .Select(u => u.UserId)
            .Take(100) // Process 100 users at a time
            .ToListAsync();
        
        foreach (var userId in activeUsers)
        {
            try
            {
                await recommendationService.GenerateRecommendationsForUserAsync(userId);
                await Task.Delay(1000, CancellationToken.None); // Rate limiting
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating recommendations for user {UserId}", userId);
            }
        }
        
        _logger.LogInformation("Completed recommendation generation for {UserCount} users", activeUsers.Count);
    }
}
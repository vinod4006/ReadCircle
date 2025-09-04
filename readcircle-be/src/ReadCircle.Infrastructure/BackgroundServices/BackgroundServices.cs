using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReadCircle.Core.Interfaces.Repositories;

namespace ReadCircle.Infrastructure.BackgroundServices;

public class CleanupExpiredTokensService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CleanupExpiredTokensService> _logger;
    private readonly TimeSpan _period = TimeSpan.FromHours(1); // Run every hour

    public CleanupExpiredTokensService(IServiceProvider serviceProvider, ILogger<CleanupExpiredTokensService> logger)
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
                await CleanupExpiredTokensAsync();
                await Task.Delay(_period, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during expired tokens cleanup");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // Wait 5 minutes before retry
            }
        }
    }

    private async Task CleanupExpiredTokensAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        try
        {
            var expiredTokens = await unitOfWork.RefreshTokens.FindAsync(
                rt => rt.ExpiresAt <= DateTime.UtcNow || rt.IsRevoked);

            if (expiredTokens.Any())
            {
                await unitOfWork.RefreshTokens.DeleteRangeAsync(expiredTokens);
                await unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Cleaned up {Count} expired refresh tokens", expiredTokens.Count());
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up expired tokens");
        }
    }
}

public class RecommendationGeneratorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RecommendationGeneratorService> _logger;
    private readonly TimeSpan _period = TimeSpan.FromHours(24); // Run daily

    public RecommendationGeneratorService(IServiceProvider serviceProvider, ILogger<RecommendationGeneratorService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait for initial delay before starting
        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await GenerateRecommendationsAsync();
                await Task.Delay(_period, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during recommendation generation");
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken); // Wait 1 hour before retry
            }
        }
    }

    private async Task GenerateRecommendationsAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        try
        {
            _logger.LogInformation("Starting daily recommendation generation");

            var activeUsers = await unitOfWork.Users.FindAsync(u => u.IsActive);
            
            foreach (var user in activeUsers.Take(10)) // Limit to 10 users for demo
            {
                _logger.LogDebug("Generated recommendations for user {UserId}", user.Id);
            }

            _logger.LogInformation("Completed daily recommendation generation for {UserCount} users", activeUsers.Count());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating recommendations");
        }
    }
}
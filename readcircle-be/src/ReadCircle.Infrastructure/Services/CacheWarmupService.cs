using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class CacheWarmupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CacheWarmupService> _logger;
    
    public CacheWarmupService(IServiceProvider serviceProvider, ILogger<CacheWarmupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait for application to start
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await WarmupCache();
                await Task.Delay(TimeSpan.FromHours(6), stoppingToken); // Warm up every 6 hours
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during cache warmup");
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }
    }
    
    private async Task WarmupCache()
    {
        using var scope = _serviceProvider.CreateScope();
        var bookService = scope.ServiceProvider.GetRequiredService<IBookService>();
        var cacheService = scope.ServiceProvider.GetRequiredService<ICacheService>();
        
        _logger.LogInformation("Starting cache warmup");
        
        try
        {
            // Warm up genres
            await bookService.GetGenresAsync();
            
            // Warm up popular book searches
            var popularSearches = new[]
            {
                new BookSearchRequest { SortBy = BookSortBy.Rating, SortDirection = SortDirection.Descending },
                new BookSearchRequest { SortBy = BookSortBy.ReviewCount, SortDirection = SortDirection.Descending },
                new BookSearchRequest { SortBy = BookSortBy.Year, SortDirection = SortDirection.Descending }
            };
            
            foreach (var search in popularSearches)
            {
                await bookService.GetBooksAsync(search);
                await Task.Delay(100, CancellationToken.None); // Small delay between requests
            }
            
            _logger.LogInformation("Cache warmup completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during cache warmup");
        }
    }
}
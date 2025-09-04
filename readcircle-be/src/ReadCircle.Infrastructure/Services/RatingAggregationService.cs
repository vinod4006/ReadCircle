using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Services;

public class RatingAggregationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RatingAggregationService> _logger;
    
    public RatingAggregationService(IServiceProvider serviceProvider, ILogger<RatingAggregationService> logger)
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
                await UpdateAllBookRatings();
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken); // Run every hour
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating book ratings");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // Wait 5 minutes before retry
            }
        }
    }
    
    private async Task UpdateAllBookRatings()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReadCircleDbContext>();
        
        var books = await context.Books.ToListAsync();
        
        foreach (var book in books)
        {
            var reviews = await context.Reviews
                .Where(r => r.BookId == book.BookId && r.DeletedAt == null)
                .ToListAsync();
            
            if (reviews.Any())
            {
                var newAverageRating = Math.Round((decimal)reviews.Average(r => r.Rating), 1);
                var newTotalReviews = reviews.Count;
                
                if (book.AverageRating != newAverageRating || book.TotalReviews != newTotalReviews)
                {
                    book.AverageRating = newAverageRating;
                    book.TotalReviews = newTotalReviews;
                    book.UpdatedAt = DateTime.UtcNow;
                }
            }
            else if (book.AverageRating != 0 || book.TotalReviews != 0)
            {
                book.AverageRating = 0;
                book.TotalReviews = 0;
                book.UpdatedAt = DateTime.UtcNow;
            }
        }
        
        var changes = await context.SaveChangesAsync();
        if (changes > 0)
        {
            _logger.LogInformation("Updated ratings for {changes} books", changes);
        }
    }
}
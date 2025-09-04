using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class RecommendationRepository : GenericRepository<Recommendation>, IRecommendationRepository
{
    public RecommendationRepository(ReadCircleDbContext context) : base(context)
    {
    }

    // Legacy methods for backward compatibility
    public async Task<IEnumerable<Recommendation>> GetUserRecommendationsAsync(Guid userId, int page, int pageSize)
    {
        return await _dbSet
            .Include(r => r.Book)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.GeneratedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<Recommendation>> GetUnviewedRecommendationsAsync(Guid userId)
    {
        // With new schema there is no IsViewed tracking; returning all for now
        return await _dbSet
            .Include(r => r.Book)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Score)
            .ToListAsync();
    }

    public Task MarkAsViewedAsync(Guid recommendationId)
    {
        // No-op: viewing state not tracked in new entity definition
        return Task.CompletedTask;
    }

    // Task 008 methods
    public async Task<List<Recommendation>> GetUserRecommendationsAsync(Guid userId, string type)
    {
        return await _dbSet
            .Include(r => r.Book)
            .Where(r => r.UserId == userId && r.RecommendationType == type)
            .OrderByDescending(r => r.Score)
            .ToListAsync();
    }
    
    public async Task SaveRecommendationsAsync(List<Recommendation> recommendations)
    {
        _context.Recommendations.AddRange(recommendations);
        await _context.SaveChangesAsync();
    }
    
    public async Task ClearUserRecommendationsAsync(Guid userId, string type)
    {
        var existingRecommendations = await _context.Recommendations
            .Where(r => r.UserId == userId && r.RecommendationType == type)
            .ToListAsync();
        
        _context.Recommendations.RemoveRange(existingRecommendations);
        await _context.SaveChangesAsync();
    }
    
    public async Task<List<Book>> GetTopRatedBooksAsync(int count, string[]? excludeGenres = null, string[]? includeGenres = null, decimal? minRating = null)
    {
        var query = _context.Books.AsQueryable();
        
        // Apply filters
        if (excludeGenres != null && excludeGenres.Length > 0)
        {
            query = query.Where(b => !excludeGenres.Any(eg => b.Genres.Contains(eg)));
        }
        
        if (includeGenres != null && includeGenres.Length > 0)
        {
            query = query.Where(b => includeGenres.Any(ig => b.Genres.Contains(ig)));
        }
        
        if (minRating.HasValue)
        {
            query = query.Where(b => b.AverageRating >= minRating.Value);
        }
        
        return await query
            .Where(b => b.TotalReviews >= 5) // Minimum review threshold for statistical significance
            .OrderByDescending(b => b.AverageRating)
            .ThenByDescending(b => b.TotalReviews)
            .Take(count)
            .ToListAsync();
    }
    
    public async Task<List<Book>> GetCollaborativeRecommendationsAsync(Guid userId, int count, string[]? excludeGenres = null)
    {
        // Find users with similar preferences
        var similarUsers = await FindSimilarUsersAsync(userId, 20);
        var similarUserIds = similarUsers.Select(u => u.UserId).ToList();
        
        if (!similarUserIds.Any())
        {
            return new List<Book>();
        }
        
        // Get books favorited by similar users
        var query = _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => similarUserIds.Contains(uf.UserId))
            .GroupBy(uf => uf.BookId)
            .Select(g => new
            {
                BookId = g.Key,
                Book = g.First().Book,
                FavoriteCount = g.Count()
            })
            .Where(x => x.Book != null);
        
        // Apply genre filters
        if (excludeGenres != null && excludeGenres.Length > 0)
        {
            query = query.Where(x => !excludeGenres.Any(eg => x.Book.Genres.Contains(eg)));
        }
        
        return await query
            .OrderByDescending(x => x.FavoriteCount)
            .ThenByDescending(x => x.Book.AverageRating)
            .Select(x => x.Book)
            .Take(count)
            .ToListAsync();
    }
    
    public async Task<List<Book>> GetContentBasedRecommendationsAsync(Guid userId, int count, string[]? excludeGenres = null)
    {
        // Get user's preferred genres based on favorites and high-rated reviews
        var userGenres = await GetUserPreferredGenresAsync(userId);
        
        if (!userGenres.Any())
        {
            return new List<Book>();
        }
        
        var query = _context.Books
            .Where(b => userGenres.Any(genre => b.Genres.Contains(genre)))
            /*.Where(b => b.AverageRating >= 3.5m)*/; // Only recommend well-rated books
        
        // Apply genre filters
        if (excludeGenres != null && excludeGenres.Length > 0)
        {
            query = query.Where(b => !excludeGenres.Any(eg => b.Genres.Contains(eg)));
        }
        
        return await query
            .OrderByDescending(b => b.AverageRating)
            .ThenByDescending(b => b.TotalReviews)
            .Take(count)
            .ToListAsync();
    }
    
    public async Task<List<Guid>> GetUserReadBooksAsync(Guid userId)
    {
        return await _context.Reviews
            .Where(r => r.UserId == userId && r.DeletedAt == null)
            .Select(r => r.BookId)
            .Distinct()
            .ToListAsync();
    }
    
    public async Task<List<Guid>> GetUserFavoriteBooksAsync(Guid userId)
    {
        return await _context.UserFavorites
            .Where(uf => uf.UserId == userId)
            .Select(uf => uf.BookId)
            .ToListAsync();
    }
    
    public async Task<List<string>> GetUserPreferredGenresAsync(Guid userId)
    {
        // Get genres from favorites
        var favoriteGenres = await _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => uf.UserId == userId)
            .SelectMany(uf => uf.Book.Genres)
            .ToListAsync();
        
        // Get genres from highly rated reviews (4+ stars)
        var reviewGenres = await _context.Reviews
            .Include(r => r.Book)
            .Where(r => r.UserId == userId && r.Rating >= 4 && r.DeletedAt == null)
            .SelectMany(r => r.Book.Genres)
            .ToListAsync();
        
        // Combine and rank genres by frequency
        var allGenres = favoriteGenres.Concat(reviewGenres);
        
        return allGenres
            .GroupBy(g => g)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .Take(5) // Top 5 preferred genres
            .ToList();
    }
    
    public async Task<List<User>> FindSimilarUsersAsync(Guid userId, int count = 10)
    {
        // Get current user's favorite books
        var userFavorites = await GetUserFavoriteBooksAsync(userId);
        
        if (!userFavorites.Any())
        {
            return new List<User>();
        }
        
        // Find users who have similar favorites
        var similarUsers = await _context.UserFavorites
            .Where(uf => userFavorites.Contains(uf.BookId) && uf.UserId != userId)
            .GroupBy(uf => uf.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                CommonBooks = g.Count()
            })
            .Where(x => x.CommonBooks >= 2) // At least 2 books in common
            .OrderByDescending(x => x.CommonBooks)
            .Take(count)
            .ToListAsync();
        
        var userIds = similarUsers.Select(x => x.UserId).ToList();
        
        return await _context.Users
            .Where(u => userIds.Contains(u.UserId))
            .ToListAsync();
    }
}

public class RefreshTokenRepository : GenericRepository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(ReadCircleDbContext context) : base(context)
    {
    }

    public async Task<RefreshToken?> GetByTokenAsync(string tokenHash)
    {
        return await _dbSet
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);
    }

    public async Task<IEnumerable<RefreshToken>> GetActiveTokensByUserAsync(Guid userId)
    {
        return await _dbSet
            .Where(rt => rt.UserId == userId && !rt.IsRevoked && rt.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();
    }

    public async Task RevokeTokenAsync(string tokenHash)
    {
        var refreshToken = await _dbSet.FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);
        if (refreshToken != null)
        {
            refreshToken.IsRevoked = true;
        }
    }

    public async Task RevokeAllUserTokensAsync(Guid userId)
    {
        var tokens = await _dbSet
            .Where(rt => rt.UserId == userId && !rt.IsRevoked)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.IsRevoked = true;
        }
    }
}
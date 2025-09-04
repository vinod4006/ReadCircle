using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(ReadCircleDbContext context) : base(context)
    {
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _dbSet.FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        return await _dbSet.FirstOrDefaultAsync(u => u.Username == username);
    }

    public async Task<bool> ExistsByEmailAsync(string email)
    {
        return await _dbSet.AnyAsync(u => u.Email == email);
    }

    public async Task<bool> ExistsByUsernameAsync(string username)
    {
        return await _dbSet.AnyAsync(u => u.Username == username);
    }

    // Task 006 Implementation
    public async Task<User?> GetUserByIdAsync(Guid userId)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);
    }
    
    public async Task<User?> GetUserByEmailAsync(string email)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);
    }
    
    public async Task<User> UpdateUserAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
        return user;
    }
    
    public async Task<UserStatsDto> GetUserStatsAsync(Guid userId)
    {
        var reviews = await _context.Reviews
            .Include(r => r.Book)
            .Where(r => r.UserId == userId && r.DeletedAt == null)
            .ToListAsync();
        
        var favorites = await _context.UserFavorites
            .Where(uf => uf.UserId == userId)
            .CountAsync();
        
        var now = DateTime.UtcNow;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);
        var startOfYear = new DateTime(now.Year, 1, 1);
        
        var reviewsThisMonth = reviews.Count(r => r.CreatedAt >= startOfMonth);
        var reviewsThisYear = reviews.Count(r => r.CreatedAt >= startOfYear);
        
        var genreDistribution = new Dictionary<string, int>();
        var allGenres = reviews.SelectMany(r => r.Book.Genres).ToList();
        
        foreach (var genre in allGenres)
        {
            genreDistribution[genre] = genreDistribution.GetValueOrDefault(genre, 0) + 1;
        }
        
        var topGenres = genreDistribution
            .OrderByDescending(kvp => kvp.Value)
            .Take(5)
            .Select(kvp => kvp.Key)
            .ToList();
        
        return new UserStatsDto
        {
            TotalReviews = reviews.Count,
            TotalFavorites = favorites,
            AverageRating = reviews.Any() ? Math.Round((decimal)reviews.Average(r => r.Rating), 1) : 0,
            GenreDistribution = genreDistribution,
            TopGenres = topGenres,
            ReviewsThisMonth = reviewsThisMonth,
            ReviewsThisYear = reviewsThisYear
        };
    }
    
    public async Task<PaginatedResponse<UserFavorite>> GetUserFavoritesAsync(Guid userId, FavoritesRequest request)
    {
        var query = _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => uf.UserId == userId);
        
        // Apply genre filter
        if (request.Genres != null && request.Genres.Length > 0)
        {
            query = query.Where(uf => request.Genres.Any(g => uf.Book.Genres.Contains(g)));
        }
        
        // Apply sorting with updated enum names
        query = request.SortBy switch
        {
            FavoritesSortBy.FavoritedAt => request.SortDirection == FavoritesSortDirection.Ascending
                ? query.OrderBy(uf => uf.CreatedAt)
                : query.OrderByDescending(uf => uf.CreatedAt),
            FavoritesSortBy.Title => request.SortDirection == FavoritesSortDirection.Ascending
                ? query.OrderBy(uf => uf.Book.Title)
                : query.OrderByDescending(uf => uf.Book.Title),
            FavoritesSortBy.Author => request.SortDirection == FavoritesSortDirection.Ascending
                ? query.OrderBy(uf => uf.Book.Author)
                : query.OrderByDescending(uf => uf.Book.Author),
            FavoritesSortBy.Rating => request.SortDirection == FavoritesSortDirection.Ascending
                ? query.OrderBy(uf => uf.Book.AverageRating)
                : query.OrderByDescending(uf => uf.Book.AverageRating),
            FavoritesSortBy.PublishedYear => request.SortDirection == FavoritesSortDirection.Ascending
                ? query.OrderBy(uf => uf.Book.PublishedYear)
                : query.OrderByDescending(uf => uf.Book.PublishedYear),
            _ => query.OrderByDescending(uf => uf.CreatedAt)
        };
        
        // Get total count
        var totalCount = await query.CountAsync();
        
        // Apply pagination
        var favorites = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();
        
        return PaginatedResponse<UserFavorite>.Create(favorites, request.Page, request.PageSize, totalCount);
    }
    
    public async Task<bool> AddToFavoritesAsync(Guid userId, Guid bookId)
    {
        // Check if already favorite
        var exists = await _context.UserFavorites
            .AnyAsync(uf => uf.UserId == userId && uf.BookId == bookId);
        
        if (exists)
        {
            return false; // Already in favorites
        }
        
        // Check if book exists
        var bookExists = await _context.Books.AnyAsync(b => b.BookId == bookId);
        if (!bookExists)
        {
            return false; // Book doesn't exist
        }
        
        var favorite = new UserFavorite
        {
            UserId = userId,
            BookId = bookId
        };
        
        _context.UserFavorites.Add(favorite);
        await _context.SaveChangesAsync();
        return true;
    }
    
    public async Task<bool> RemoveFromFavoritesAsync(Guid userId, Guid bookId)
    {
        var favorite = await _context.UserFavorites
            .FirstOrDefaultAsync(uf => uf.UserId == userId && uf.BookId == bookId);
        
        if (favorite == null)
        {
            return false; // Not in favorites
        }
        
        _context.UserFavorites.Remove(favorite);
        await _context.SaveChangesAsync();
        return true;
    }
    
    public async Task<bool> IsBookFavoriteAsync(Guid userId, Guid bookId)
    {
        return await _context.UserFavorites
            .AnyAsync(uf => uf.UserId == userId && uf.BookId == bookId);
    }
    
    public async Task<List<string>> GetUserFavoriteGenresAsync(Guid userId)
    {
        var genres = await _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => uf.UserId == userId)
            .SelectMany(uf => uf.Book.Genres)
            .GroupBy(g => g)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .ToListAsync();
        
        return genres;
    }
}
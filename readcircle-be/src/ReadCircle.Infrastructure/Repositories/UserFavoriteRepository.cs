using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class UserFavoriteRepository : GenericRepository<UserFavorite>, IUserFavoriteRepository
{
    public UserFavoriteRepository(ReadCircleDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<UserFavorite>> GetUserFavoritesAsync(Guid userId, int page, int pageSize)
    {
        return await _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => uf.UserId == userId)
            .OrderByDescending(uf => uf.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<bool> IsFavoriteAsync(Guid userId, Guid bookId)
    {
        return await _context.UserFavorites
            .AnyAsync(uf => uf.UserId == userId && uf.BookId == bookId);
    }

    public async Task<UserFavorite?> GetFavoriteAsync(Guid userId, Guid bookId)
    {
        return await _context.UserFavorites
            .FirstOrDefaultAsync(uf => uf.UserId == userId && uf.BookId == bookId);
    }
}
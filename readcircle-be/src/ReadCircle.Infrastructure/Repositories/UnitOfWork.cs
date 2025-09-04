using Microsoft.EntityFrameworkCore.Storage;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ReadCircleDbContext _context;
    private IDbContextTransaction? _transaction;

    public UnitOfWork(ReadCircleDbContext context)
    {
        _context = context;
        Users = new UserRepository(_context);
        Books = new BookRepository(_context);
        Reviews = new ReviewRepository(_context);
        UserFavorites = new UserFavoriteRepository(_context);
        Recommendations = new RecommendationRepository(_context);
        RefreshTokens = new RefreshTokenRepository(_context);
    }

    public IUserRepository Users { get; }
    public IBookRepository Books { get; }
    public IReviewRepository Reviews { get; }
    public IUserFavoriteRepository UserFavorites { get; }
    public IRecommendationRepository Recommendations { get; }
    public IRefreshTokenRepository RefreshTokens { get; }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _transaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
using ReadCircle.Core.DTOs.Books;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Reviews;
using ReadCircle.Core.Entities;

namespace ReadCircle.Core.Interfaces.Repositories;

public interface IUserRepository : IGenericRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByUsernameAsync(string username);
    Task<bool> ExistsByEmailAsync(string email);
    Task<bool> ExistsByUsernameAsync(string username);
    
    // Task 006 methods - using fully qualified types to avoid ambiguity
    Task<User?> GetUserByIdAsync(Guid userId);
    Task<User?> GetUserByEmailAsync(string email);
    Task<User> UpdateUserAsync(User user);
    Task<ReadCircle.Core.DTOs.Common.UserStatsDto> GetUserStatsAsync(Guid userId);
    Task<PaginatedResponse<UserFavorite>> GetUserFavoritesAsync(Guid userId, ReadCircle.Core.DTOs.Common.FavoritesRequest request);
    Task<bool> AddToFavoritesAsync(Guid userId, Guid bookId);
    Task<bool> RemoveFromFavoritesAsync(Guid userId, Guid bookId);
    Task<bool> IsBookFavoriteAsync(Guid userId, Guid bookId);
    Task<List<string>> GetUserFavoriteGenresAsync(Guid userId);
}

public interface IBookRepository : IGenericRepository<Book>
{
    Task<PaginatedResponse<Book>> GetBooksAsync(BookSearchRequest request);
    Task<Book?> GetBookByIdAsync(Guid bookId);
    Task<Book?> GetBookWithReviewsAsync(Guid bookId, Guid? userId = null);
    Task<List<string>> GetAllGenresAsync();
    Task UpdateBookRatingAsync(Guid bookId);
    Task<bool> IsBookFavoriteAsync(Guid bookId, Guid userId);
    
    // Legacy methods for backward compatibility
    Task<Book?> GetByISBNAsync(string isbn);
    Task<IEnumerable<Book>> SearchBooksAsync(string query, int page, int pageSize);
    Task<IEnumerable<Book>> GetBooksByGenreAsync(string genre, int page, int pageSize);
    Task<IEnumerable<Book>> GetBooksByAuthorAsync(string author, int page, int pageSize);
    Task UpdateAverageRatingAsync(Guid bookId);
}

public interface IReviewRepository : IGenericRepository<Review>
{
    Task<PaginatedResponse<Review>> GetReviewsAsync(ReviewSearchRequest request);
    Task<Review?> GetReviewByIdAsync(Guid reviewId);
    Task<Review?> GetUserReviewForBookAsync(Guid userId, Guid bookId);
    Task<Review> CreateReviewAsync(Review review);
    Task<Review> UpdateReviewAsync(Review review);
    Task DeleteReviewAsync(Guid reviewId);
    Task<bool> UserOwnsReviewAsync(Guid reviewId, Guid userId);
    Task<List<Review>> GetUserReviewsAsync(Guid userId);
    Task<int> GetTotalReviewsCountAsync();
    Task<double> GetAverageRatingAsync();
    
    // Legacy methods for backward compatibility  
    Task<IEnumerable<Review>> GetReviewsByBookAsync(Guid bookId, int page, int pageSize);
    Task<IEnumerable<Review>> GetReviewsByUserAsync(Guid userId, int page, int pageSize);
    Task<decimal?> GetAverageRatingForBookAsync(Guid bookId);
    Task<int> GetReviewCountForBookAsync(Guid bookId);
}

public interface IUserFavoriteRepository : IGenericRepository<UserFavorite>
{
    Task<IEnumerable<UserFavorite>> GetUserFavoritesAsync(Guid userId, int page, int pageSize);
    Task<bool> IsFavoriteAsync(Guid userId, Guid bookId);
    Task<UserFavorite?> GetFavoriteAsync(Guid userId, Guid bookId);
}

public interface IRecommendationRepository : IGenericRepository<Recommendation>
{
    // Legacy methods for backward compatibility
    Task<IEnumerable<Recommendation>> GetUserRecommendationsAsync(Guid userId, int page, int pageSize);
    Task<IEnumerable<Recommendation>> GetUnviewedRecommendationsAsync(Guid userId);
    Task MarkAsViewedAsync(Guid recommendationId);
    
    // Task 008 methods
    Task<List<Recommendation>> GetUserRecommendationsAsync(Guid userId, string type);
    Task SaveRecommendationsAsync(List<Recommendation> recommendations);
    Task ClearUserRecommendationsAsync(Guid userId, string type);
    Task<List<Book>> GetTopRatedBooksAsync(int count, string[]? excludeGenres = null, string[]? includeGenres = null, decimal? minRating = null);
    Task<List<Book>> GetCollaborativeRecommendationsAsync(Guid userId, int count, string[]? excludeGenres = null);
    Task<List<Book>> GetContentBasedRecommendationsAsync(Guid userId, int count, string[]? excludeGenres = null);
    Task<List<Guid>> GetUserReadBooksAsync(Guid userId);
    Task<List<Guid>> GetUserFavoriteBooksAsync(Guid userId);
    Task<List<string>> GetUserPreferredGenresAsync(Guid userId);
    Task<List<User>> FindSimilarUsersAsync(Guid userId, int count = 10);
}

public interface IRefreshTokenRepository : IGenericRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task<IEnumerable<RefreshToken>> GetActiveTokensByUserAsync(Guid userId);
    Task RevokeTokenAsync(string token);
    Task RevokeAllUserTokensAsync(Guid userId);
}
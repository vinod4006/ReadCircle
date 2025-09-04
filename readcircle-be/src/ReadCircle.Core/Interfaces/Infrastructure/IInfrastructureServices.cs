using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Entities;

namespace ReadCircle.Core.Interfaces.Infrastructure;

public interface ITokenService
{
    string GenerateAccessToken(Guid userId, string email, string username);
    string GenerateRefreshToken();
    bool ValidateAccessToken(string token);
    Guid? GetUserIdFromToken(string token);
    DateTime GetTokenExpiration(string token);
}

public interface IPasswordService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hashedPassword);
}

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    Task SendEmailConfirmationAsync(string to, string confirmationLink);
    Task SendPasswordResetAsync(string to, string resetLink);
}

public interface IOpenAIService
{
    // Task 009 methods
    Task<List<RecommendationDto>> GetLLMRecommendationsAsync(User user, List<Book> userFavorites, List<Review> userReviews, int count = 5);
    Task<bool> IsWithinBudgetAsync();
    Task<bool> CanUserRequestAsync(Guid userId);
    Task TrackUsageAsync(Guid userId, decimal cost, int tokens);
    Task<string> GenerateBookSummaryAsync(Book book);
    Task<List<string>> ExtractGenresFromDescriptionAsync(string description);
    Task<decimal> GetCurrentMonthUsageAsync();
    
    // Legacy methods for backward compatibility
    Task<string> GenerateBookRecommendationsAsync(Guid userId, int count = 5);
    Task<string> GenerateBookSummaryAsync(string isbn);
    Task<decimal> GetRecommendationBudgetUsageAsync();
}
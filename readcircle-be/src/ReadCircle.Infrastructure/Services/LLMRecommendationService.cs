using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Infrastructure.Services;

public class LLMRecommendationService
{
    private readonly IOpenAIService _openAIService;
    private readonly IBookRepository _bookRepository;
    private readonly IUserRepository _userRepository;
    private readonly IReviewRepository _reviewRepository;
    private readonly ReadCircleDbContext _context;
    
    public LLMRecommendationService(
        IOpenAIService openAIService,
        IBookRepository bookRepository,
        IUserRepository userRepository,
        IReviewRepository reviewRepository,
        ReadCircleDbContext context)
    {
        _openAIService = openAIService;
        _bookRepository = bookRepository;
        _userRepository = userRepository;
        _reviewRepository = reviewRepository;
        _context = context;
    }
    
    public async Task<ApiResponse<RecommendationResponse>> GetLLMRecommendationsAsync(Guid userId, RecommendationRequest request)
    {
        // Get user with reading history
        var user = await _userRepository.GetUserByIdAsync(userId);
        if (user == null)
        {
            return ApiResponse<RecommendationResponse>.ErrorResult("User not found");
        }
        
        // Get user's favorites
        var userFavorites = await _context.UserFavorites
            .Include(uf => uf.Book)
            .Where(uf => uf.UserId == userId)
            .Select(uf => uf.Book)
            .Take(20)
            .ToListAsync();
        
        // Get user's reviews
        var userReviews = await _context.Reviews
            .Include(r => r.Book)
            .Where(r => r.UserId == userId && r.DeletedAt == null)
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .ToListAsync();
        
        if (!userFavorites.Any() && !userReviews.Any())
        {
            return ApiResponse<RecommendationResponse>.ErrorResult(
                "User needs to have some favorites or reviews to get LLM recommendations");
        }
        
        // Get LLM recommendations
        var llmRecommendations = await _openAIService.GetLLMRecommendationsAsync(user, userFavorites, userReviews, request.Count);
        
        if (!llmRecommendations.Any())
        {
            return ApiResponse<RecommendationResponse>.ErrorResult(
                "Unable to generate LLM recommendations at this time");
        }
        
        // Try to match LLM recommendations with actual books in database
        var enhancedRecommendations = await MatchWithRealBooksAsync(llmRecommendations, request);
        
        var response = new RecommendationResponse
        {
            Recommendations = enhancedRecommendations,
            Algorithm = "LLM-Enhanced",
            GeneratedAt = DateTime.UtcNow,
            Metadata = new Dictionary<string, object>
            {
                { "requestedCount", request.Count },
                { "actualCount", enhancedRecommendations.Count },
                { "userId", userId },
                { "llmRecommendationsCount", llmRecommendations.Count },
                { "userFavoritesCount", userFavorites.Count },
                { "userReviewsCount", userReviews.Count }
            }
        };
        
        return ApiResponse<RecommendationResponse>.SuccessResult(response, "LLM recommendations generated successfully");
    }
    
    private async Task<List<RecommendationDto>> MatchWithRealBooksAsync(List<RecommendationDto> llmRecommendations, RecommendationRequest request)
    {
        var enhancedRecommendations = new List<RecommendationDto>();
        
        foreach (var llmRec in llmRecommendations)
        {
            // Try to find exact match by title and author
            var exactMatch = await _context.Books
                .FirstOrDefaultAsync(b => 
                    b.Title.ToLower() == llmRec.Title.ToLower() && 
                    b.Author.ToLower() == llmRec.Author.ToLower());
            
            if (exactMatch != null)
            {
                // Use real book data
                enhancedRecommendations.Add(new RecommendationDto
                {
                    BookId = exactMatch.BookId,
                    Title = exactMatch.Title,
                    Author = exactMatch.Author,
                    Description = exactMatch.Description,
                    CoverImageUrl = exactMatch.CoverImageUrl,
                    Genres = exactMatch.Genres,
                    PublishedYear = exactMatch.PublishedYear,
                    AverageRating = exactMatch.AverageRating,
                    TotalReviews = exactMatch.TotalReviews,
                    CreatedAt = exactMatch.CreatedAt,
                    RecommendationType = "LLM-Matched",
                    Score = llmRec.Score,
                    Reason = llmRec.Reason,
                    GeneratedAt = llmRec.GeneratedAt
                });
            }
            else
            {
                // Try partial match by title
                var partialMatch = await _context.Books
                    .Where(b => b.Title.ToLower().Contains(llmRec.Title.ToLower()) ||
                               llmRec.Title.ToLower().Contains(b.Title.ToLower()))
                    .FirstOrDefaultAsync();
                
                if (partialMatch != null)
                {
                    enhancedRecommendations.Add(new RecommendationDto
                    {
                        BookId = partialMatch.BookId,
                        Title = partialMatch.Title,
                        Author = partialMatch.Author,
                        Description = partialMatch.Description,
                        CoverImageUrl = partialMatch.CoverImageUrl,
                        Genres = partialMatch.Genres,
                        PublishedYear = partialMatch.PublishedYear,
                        AverageRating = partialMatch.AverageRating,
                        TotalReviews = partialMatch.TotalReviews,
                        CreatedAt = partialMatch.CreatedAt,
                        RecommendationType = "LLM-Similar",
                        Score = llmRec.Score * 0.8m, // Slightly lower score for partial matches
                        Reason = $"Similar to AI recommendation: {llmRec.Reason}",
                        GeneratedAt = llmRec.GeneratedAt
                    });
                }
                else
                {
                    // Find books with similar genres
                    var genreMatch = await _context.Books
                        .Where(b => llmRec.Genres.Any(g => b.Genres.Contains(g)))
                        .OrderByDescending(b => b.AverageRating)
                        .FirstOrDefaultAsync();
                    
                    if (genreMatch != null)
                    {
                        enhancedRecommendations.Add(new RecommendationDto
                        {
                            BookId = genreMatch.BookId,
                            Title = genreMatch.Title,
                            Author = genreMatch.Author,
                            Description = genreMatch.Description,
                            CoverImageUrl = genreMatch.CoverImageUrl,
                            Genres = genreMatch.Genres,
                            PublishedYear = genreMatch.PublishedYear,
                            AverageRating = genreMatch.AverageRating,
                            TotalReviews = genreMatch.TotalReviews,
                            CreatedAt = genreMatch.CreatedAt,
                            RecommendationType = "LLM-Genre",
                            Score = llmRec.Score * 0.6m, // Lower score for genre-only matches
                            Reason = $"Recommended in similar genre as AI suggestion ({string.Join(", ", llmRec.Genres)})",
                            GeneratedAt = llmRec.GeneratedAt
                        });
                    }
                }
            }
        }
        
        // If we don't have enough matches, fill with fallback recommendations
        if (enhancedRecommendations.Count < request.Count)
        {
            var fallbackRecommendations = await GetFallbackRecommendationsAsync(
                request.Count - enhancedRecommendations.Count, 
                enhancedRecommendations.Select(r => r.BookId).ToList());
            
            enhancedRecommendations.AddRange(fallbackRecommendations);
        }
        
        return enhancedRecommendations.Take(request.Count).ToList();
    }
    
    private async Task<List<RecommendationDto>> GetFallbackRecommendationsAsync(int count, List<Guid> excludeBookIds)
    {
        var fallbackBooks = await _context.Books
            .Where(b => !excludeBookIds.Contains(b.BookId) && b.AverageRating >= 4.0m)
            .OrderByDescending(b => b.AverageRating)
            .ThenByDescending(b => b.TotalReviews)
            .Take(count)
            .ToListAsync();
        
        return fallbackBooks.Select(book => new RecommendationDto
        {
            BookId = book.BookId,
            Title = book.Title,
            Author = book.Author,
            Description = book.Description,
            CoverImageUrl = book.CoverImageUrl,
            Genres = book.Genres,
            PublishedYear = book.PublishedYear,
            AverageRating = book.AverageRating,
            TotalReviews = book.TotalReviews,
            CreatedAt = book.CreatedAt,
            RecommendationType = "LLM-Fallback",
            Score = book.AverageRating / 5.0m,
            Reason = "Popular book recommended as fallback",
            GeneratedAt = DateTime.UtcNow
        }).ToList();
    }
}
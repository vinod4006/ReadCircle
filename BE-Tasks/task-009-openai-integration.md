# Task 009: OpenAI Integration for Enhanced Recommendations

## Objective
Integrate OpenAI API for intelligent book recommendations using user reading history, preferences, and contextual prompts with cost controls and fallback mechanisms.

## Prerequisites
- Task 008 completed
- Basic recommendation engine working
- OpenAI API key configured
- Cost monitoring setup

## Tasks

### 9.1 Create OpenAI Configuration and Settings

#### ReadCircle.Core/Common/OpenAISettings.cs
```csharp
namespace ReadCircle.Core.Common;

public class OpenAISettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gpt-4-turbo-preview";
    public int MaxTokens { get; set; } = 1000;
    public decimal Temperature { get; set; } = 0.7m;
    public decimal MonthlyBudget { get; set; } = 50.0m;
    public int MaxRequestsPerUser { get; set; } = 10;
    public TimeSpan RequestCooldown { get; set; } = TimeSpan.FromMinutes(5);
    public bool EnableCostTracking { get; set; } = true;
    public string Organization { get; set; } = string.Empty;
}
```

### 9.2 Create OpenAI Service Interface and Implementation

#### ReadCircle.Core/Interfaces/Services/IOpenAIService.cs
```csharp
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Entities;

namespace ReadCircle.Core.Interfaces.Services;

public interface IOpenAIService
{
    Task<List<RecommendationDto>> GetLLMRecommendationsAsync(User user, List<Book> userFavorites, List<Review> userReviews, int count = 5);
    Task<bool> IsWithinBudgetAsync();
    Task<bool> CanUserRequestAsync(Guid userId);
    Task TrackUsageAsync(Guid userId, decimal cost, int tokens);
    Task<string> GenerateBookSummaryAsync(Book book);
    Task<List<string>> ExtractGenresFromDescriptionAsync(string description);
    Task<decimal> GetCurrentMonthUsageAsync();
}
```

#### ReadCircle.Infrastructure/Services/OpenAIService.cs
```csharp
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Infrastructure;
using ReadCircle.Core.Interfaces.Services;
using ReadCircle.Infrastructure.Data;
using System.Text.Json;

namespace ReadCircle.Infrastructure.Services;

public class OpenAIService : IOpenAIService
{
    private readonly ChatClient _chatClient;
    private readonly OpenAISettings _settings;
    private readonly ICacheService _cacheService;
    private readonly ReadCircleDbContext _context;
    private readonly ILogger<OpenAIService> _logger;
    
    public OpenAIService(
        IOptions<OpenAISettings> settings,
        ICacheService cacheService,
        ReadCircleDbContext context,
        ILogger<OpenAIService> logger)
    {
        _settings = settings.Value;
        _cacheService = cacheService;
        _context = context;
        _logger = logger;
        
        var client = new OpenAI.OpenAIClient(_settings.ApiKey);
        _chatClient = client.GetChatClient(_settings.Model);
    }
    
    public async Task<List<RecommendationDto>> GetLLMRecommendationsAsync(
        User user, 
        List<Book> userFavorites, 
        List<Review> userReviews, 
        int count = 5)
    {
        try
        {
            // Check budget and rate limits
            if (!await IsWithinBudgetAsync())
            {
                _logger.LogWarning("OpenAI budget exceeded, skipping LLM recommendations");
                return new List<RecommendationDto>();
            }
            
            if (!await CanUserRequestAsync(user.UserId))
            {
                _logger.LogWarning("User {UserId} has exceeded OpenAI request limits", user.UserId);
                return new List<RecommendationDto>();
            }
            
            // Check cache first
            var cacheKey = GenerateCacheKey(user.UserId, userFavorites, userReviews, count);
            var cached = await _cacheService.GetAsync<List<RecommendationDto>>(cacheKey);
            if (cached != null)
            {
                return cached;
            }
            
            // Build prompt
            var prompt = BuildRecommendationPrompt(user, userFavorites, userReviews, count);
            
            // Make OpenAI request
            var messages = new[]
            {
                new SystemChatMessage("You are a knowledgeable book recommendation expert. Provide personalized book recommendations based on user preferences and reading history. Return recommendations in the specified JSON format only."),
                new UserChatMessage(prompt)
            };
            
            var options = new ChatCompletionOptions
            {
                MaxTokens = _settings.MaxTokens,
                Temperature = (float)_settings.Temperature
            };
            
            var response = await _chatClient.CompleteChatAsync(messages, options);
            
            // Track usage
            var usage = response.Value.Usage;
            var cost = CalculateCost(usage.TotalTokens);
            await TrackUsageAsync(user.UserId, cost, usage.TotalTokens);
            
            // Parse response
            var recommendations = ParseOpenAIResponse(response.Value.Content[0].Text);
            
            // Cache the result
            if (recommendations.Any())
            {
                await _cacheService.SetAsync(cacheKey, recommendations, TimeSpan.FromDays(7));
            }
            
            return recommendations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting LLM recommendations for user {UserId}", user.UserId);
            return new List<RecommendationDto>();
        }
    }
    
    public async Task<bool> IsWithinBudgetAsync()
    {
        var currentUsage = await GetCurrentMonthUsageAsync();
        return currentUsage < _settings.MonthlyBudget;
    }
    
    public async Task<bool> CanUserRequestAsync(Guid userId)
    {
        var cacheKey = $"openai:user_requests:{userId}:{DateTime.UtcNow:yyyy-MM-dd-HH}";
        var currentRequests = await _cacheService.GetStringAsync(cacheKey);
        
        if (int.TryParse(currentRequests, out var count))
        {
            return count < _settings.MaxRequestsPerUser;
        }
        
        return true;
    }
    
    public async Task TrackUsageAsync(Guid userId, decimal cost, int tokens)
    {
        if (!_settings.EnableCostTracking)
            return;
        
        try
        {
            // Track user requests per hour
            var requestCacheKey = $"openai:user_requests:{userId}:{DateTime.UtcNow:yyyy-MM-dd-HH}";
            var currentRequests = await _cacheService.GetStringAsync(requestCacheKey);
            var newCount = int.TryParse(currentRequests, out var count) ? count + 1 : 1;
            await _cacheService.SetStringAsync(requestCacheKey, newCount.ToString(), TimeSpan.FromHours(1));
            
            // Track monthly usage
            var usageCacheKey = $"openai:monthly_usage:{DateTime.UtcNow:yyyy-MM}";
            var currentUsage = await _cacheService.GetStringAsync(usageCacheKey);
            var newUsage = decimal.TryParse(currentUsage, out var usage) ? usage + cost : cost;
            await _cacheService.SetStringAsync(usageCacheKey, newUsage.ToString(), TimeSpan.FromDays(31));
            
            // Log usage
            _logger.LogInformation("OpenAI usage tracked: User {UserId}, Cost ${Cost:F4}, Tokens {Tokens}", 
                userId, cost, tokens);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error tracking OpenAI usage for user {UserId}", userId);
        }
    }
    
    public async Task<string> GenerateBookSummaryAsync(Book book)
    {
        try
        {
            var cacheKey = $"openai:book_summary:{book.BookId}";
            var cached = await _cacheService.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cached))
            {
                return cached;
            }
            
            var prompt = $"Generate a compelling 2-3 sentence summary for this book:\\n\\nTitle: {book.Title}\\nAuthor: {book.Author}\\nDescription: {book.Description}\\nGenres: {string.Join(\", \", book.Genres)}";
            
            var messages = new[]
            {
                new SystemChatMessage("You are a literary expert who creates engaging book summaries."),
                new UserChatMessage(prompt)
            };
            
            var response = await _chatClient.CompleteChatAsync(messages, new ChatCompletionOptions
            {
                MaxTokens = 150,
                Temperature = 0.7f
            });
            
            var summary = response.Value.Content[0].Text.Trim();
            await _cacheService.SetStringAsync(cacheKey, summary, TimeSpan.FromDays(30));
            
            return summary;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating summary for book {BookId}", book.BookId);
            return book.Description ?? "No description available.";
        }
    }
    
    public async Task<List<string>> ExtractGenresFromDescriptionAsync(string description)
    {
        try
        {
            var prompt = $"Extract and return only the literary genres that best describe this book description. Return as a JSON array of strings:\\n\\n{description}";
            
            var messages = new[]
            {
                new SystemChatMessage("You are a librarian expert in categorizing books by genre. Return only a JSON array of genre strings."),
                new UserChatMessage(prompt)
            };
            
            var response = await _chatClient.CompleteChatAsync(messages, new ChatCompletionOptions
            {
                MaxTokens = 100,
                Temperature = 0.3f
            });
            
            var genresJson = response.Value.Content[0].Text.Trim();
            return JsonSerializer.Deserialize<List<string>>(genresJson) ?? new List<string>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting genres from description");
            return new List<string>();
        }
    }
    
    public async Task<decimal> GetCurrentMonthUsageAsync()
    {
        var usageCacheKey = $"openai:monthly_usage:{DateTime.UtcNow:yyyy-MM}";
        var currentUsage = await _cacheService.GetStringAsync(usageCacheKey);
        return decimal.TryParse(currentUsage, out var usage) ? usage : 0;
    }
    
    private string BuildRecommendationPrompt(User user, List<Book> userFavorites, List<Review> userReviews, int count)
    {
        var prompt = $@"Generate {count} personalized book recommendations for {user.Name}.

User Profile:
- Name: {user.Name}
- Member since: {user.CreatedAt:yyyy-MM-dd}

Favorite Books:
{string.Join("\\n", userFavorites.Take(10).Select(b => $"- {b.Title} by {b.Author} ({string.Join(\", \", b.Genres)})"))}

Recent Reviews (Rating 1-5):
{string.Join("\\n", userReviews.OrderByDescending(r => r.CreatedAt).Take(10).Select(r => $"- {r.Book.Title} ({r.Rating}/5): {r.Text.Substring(0, Math.Min(100, r.Text.Length))}..."))}

Please recommend {count} books that would appeal to this user based on their preferences. Consider:
1. Similar genres to their favorites
2. Authors they might enjoy
3. Books with themes they've rated highly
4. Current popular books in their preferred genres

Return the response as a JSON array with this exact format:
[
  {{
    \"title\": \"Book Title\",
    \"author\": \"Author Name\",
    \"genres\": [\"Genre1\", \"Genre2\"],
    \"reason\": \"Why this book is recommended based on user preferences\",
    \"score\": 0.95
  }}
]

Important: Return ONLY the JSON array, no additional text or formatting.";

        return prompt;
    }
    
    private List<RecommendationDto> ParseOpenAIResponse(string response)
    {
        try
        {
            // Clean up the response
            var cleanResponse = response.Trim();
            if (cleanResponse.StartsWith("```json"))
            {
                cleanResponse = cleanResponse.Substring(7);
            }
            if (cleanResponse.EndsWith("```"))
            {
                cleanResponse = cleanResponse.Substring(0, cleanResponse.Length - 3);
            }
            
            var recommendations = JsonSerializer.Deserialize<List<OpenAIRecommendation>>(cleanResponse);
            
            return recommendations?.Select(r => new RecommendationDto
            {
                BookId = Guid.NewGuid(), // Temporary ID for LLM recommendations
                Title = r.Title,
                Author = r.Author,
                Genres = r.Genres,
                RecommendationType = "LLM",
                Score = r.Score,
                Reason = r.Reason,
                GeneratedAt = DateTime.UtcNow,
                // Other properties will be filled when matching with actual books
                Description = $"AI-recommended book: {r.Reason}",
                AverageRating = 0,
                TotalReviews = 0,
                CreatedAt = DateTime.UtcNow
            }).ToList() ?? new List<RecommendationDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing OpenAI response: {Response}", response);
            return new List<RecommendationDto>();
        }
    }
    
    private static string GenerateCacheKey(Guid userId, List<Book> favorites, List<Review> reviews, int count)
    {
        var favoriteIds = string.Join(\",\", favorites.Select(b => b.BookId).OrderBy(id => id));
        var reviewIds = string.Join(\",\", reviews.Select(r => r.ReviewId).OrderBy(id => id));
        var input = $\"{userId}_{favoriteIds}_{reviewIds}_{count}\";
        return $\"openai:recommendations:{input.GetHashCode()}\";
    }
    
    private decimal CalculateCost(int totalTokens)
    {
        // GPT-4 Turbo pricing (as of 2024)
        // Input: $0.01 per 1K tokens
        // Output: $0.03 per 1K tokens
        // Approximating 70% input, 30% output
        var inputTokens = totalTokens * 0.7m;
        var outputTokens = totalTokens * 0.3m;
        
        var inputCost = (inputTokens / 1000) * 0.01m;
        var outputCost = (outputTokens / 1000) * 0.03m;
        
        return inputCost + outputCost;
    }
    
    private class OpenAIRecommendation
    {
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string[] Genres { get; set; } = Array.Empty<string>();
        public string Reason { get; set; } = string.Empty;
        public decimal Score { get; set; }
    }
}
```

### 9.3 Create Enhanced LLM Recommendation Service

#### ReadCircle.Infrastructure/Services/LLMRecommendationService.cs
```csharp
using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Interfaces.Repositories;
using ReadCircle.Core.Interfaces.Services;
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
            return ApiResponse<RecommendationResponse>.ErrorResult(\"User not found\");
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
                \"User needs to have some favorites or reviews to get LLM recommendations\");
        }
        
        // Get LLM recommendations
        var llmRecommendations = await _openAIService.GetLLMRecommendationsAsync(user, userFavorites, userReviews, request.Count);
        
        if (!llmRecommendations.Any())
        {
            return ApiResponse<RecommendationResponse>.ErrorResult(
                \"Unable to generate LLM recommendations at this time\");
        }
        
        // Try to match LLM recommendations with actual books in database
        var enhancedRecommendations = await MatchWithRealBooksAsync(llmRecommendations, request);
        
        var response = new RecommendationResponse
        {
            Recommendations = enhancedRecommendations,
            Algorithm = \"LLM-Enhanced\",
            GeneratedAt = DateTime.UtcNow,
            Metadata = new Dictionary<string, object>
            {
                { \"requestedCount\", request.Count },
                { \"actualCount\", enhancedRecommendations.Count },
                { \"userId\", userId },
                { \"llmRecommendationsCount\", llmRecommendations.Count },
                { \"userFavoritesCount\", userFavorites.Count },
                { \"userReviewsCount\", userReviews.Count }
            }
        };
        
        return ApiResponse<RecommendationResponse>.SuccessResult(response, \"LLM recommendations generated successfully\");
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
                    RecommendationType = \"LLM-Matched\",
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
                        RecommendationType = \"LLM-Similar\",
                        Score = llmRec.Score * 0.8m, // Slightly lower score for partial matches
                        Reason = $\"Similar to AI recommendation: {llmRec.Reason}\",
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
                            RecommendationType = \"LLM-Genre\",
                            Score = llmRec.Score * 0.6m, // Lower score for genre-only matches
                            Reason = $\"Recommended in similar genre as AI suggestion ({string.Join(\", \", llmRec.Genres)})\",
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
            RecommendationType = \"LLM-Fallback\",
            Score = book.AverageRating / 5.0m,
            Reason = \"Popular book recommended as fallback\",
            GeneratedAt = DateTime.UtcNow
        }).ToList();
    }
}
```

### 9.4 Update Recommendation Service with LLM Integration

#### Update ReadCircle.Infrastructure/Services/RecommendationService.cs
```csharp
// Add LLMRecommendationService as dependency and implement LLM method

private readonly LLMRecommendationService _llmService;

public RecommendationService(
    IRecommendationRepository recommendationRepository,
    LLMRecommendationService llmService)
{
    _recommendationRepository = recommendationRepository;
    _llmService = llmService;
}

public async Task<ApiResponse<RecommendationResponse>> GetLLMRecommendationsAsync(Guid userId, RecommendationRequest request)
{
    return await _llmService.GetLLMRecommendationsAsync(userId, request);
}

// Update GetRecommendationsAsync to include LLM in mixed recommendations
public async Task<ApiResponse<RecommendationResponse>> GetRecommendationsAsync(Guid userId, RecommendationRequest request)
{
    // ... existing code ...
    
    case RecommendationType.LLM:
        return await GetLLMRecommendationsAsync(userId, request);
    
    case RecommendationType.Mixed:
    default:
        // Updated mix including LLM
        var topRatedCount = request.Count / 4;
        var collaborativeCount = request.Count / 4;
        var contentBasedCount = request.Count / 4;
        var llmCount = request.Count - topRatedCount - collaborativeCount - contentBasedCount;
        
        var topRated = await GetTopRatedBooksAsync(topRatedCount, request);
        var collaborative = await GetCollaborativeBooksAsync(userId, collaborativeCount, request);
        var contentBased = await GetContentBasedBooksAsync(userId, contentBasedCount, request);
        var llmRecommendations = await GetLLMBooksAsync(userId, llmCount, request);
        
        recommendations.AddRange(topRated);
        recommendations.AddRange(collaborative);
        recommendations.AddRange(contentBased);
        recommendations.AddRange(llmRecommendations);
        
        // ... rest of the code ...
}

private async Task<List<RecommendationDto>> GetLLMBooksAsync(Guid userId, int count, RecommendationRequest request)
{
    if (count <= 0) return new List<RecommendationDto>();
    
    try
    {
        var result = await GetLLMRecommendationsAsync(userId, new RecommendationRequest { Count = count });
        return result.Data?.Recommendations ?? new List<RecommendationDto>();
    }
    catch
    {
        // Fallback to other recommendations if LLM fails
        return new List<RecommendationDto>();
    }
}
```

### 9.5 Add LLM Endpoint to Recommendations Controller

#### Update ReadCircle.Api/Controllers/RecommendationsController.cs
```csharp
/// <summary>
/// Get LLM-powered recommendations
/// </summary>
[HttpGet(\"llm\")]
[Authorize]
public async Task<IActionResult> GetLLMRecommendations([FromQuery] RecommendationRequest request)
{
    var userId = GetCurrentUserId();
    if (userId == null)
    {
        return Unauthorized();
    }
    
    var result = await _recommendationService.GetLLMRecommendationsAsync(userId.Value, request);
    
    if (!result.Success)
    {
        return BadRequest(result);
    }
    
    return Ok(result);
}
```

### 9.6 Create OpenAI Budget Monitoring Service

#### ReadCircle.Infrastructure/Services/OpenAIBudgetMonitorService.cs
```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.Services;

public class OpenAIBudgetMonitorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OpenAIBudgetMonitorService> _logger;
    
    public OpenAIBudgetMonitorService(IServiceProvider serviceProvider, ILogger<OpenAIBudgetMonitorService> logger)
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
                using var scope = _serviceProvider.CreateScope();
                var openAIService = scope.ServiceProvider.GetRequiredService<IOpenAIService>();
                
                var currentUsage = await openAIService.GetCurrentMonthUsageAsync();
                var isWithinBudget = await openAIService.IsWithinBudgetAsync();
                
                _logger.LogInformation(\"OpenAI monthly usage: ${Usage:F2}, Within budget: {WithinBudget}\", 
                    currentUsage, isWithinBudget);
                
                if (!isWithinBudget)
                {
                    _logger.LogWarning(\"OpenAI monthly budget exceeded! Current usage: ${Usage:F2}\", currentUsage);
                }
                
                // Check every hour
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, \"Error monitoring OpenAI budget\");
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
        }
    }
}
```

### 9.7 Create OpenAI Admin Controller

#### ReadCircle.Api/Controllers/OpenAIController.cs
```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReadCircle.Core.DTOs.Common;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Api.Controllers;

[ApiController]
[Route(\"api/v1/[controller]\")]
[Authorize] // Add role-based authorization for admin access
public class OpenAIController : ControllerBase
{
    private readonly IOpenAIService _openAIService;
    
    public OpenAIController(IOpenAIService openAIService)
    {
        _openAIService = openAIService;
    }
    
    /// <summary>
    /// Get current OpenAI usage statistics
    /// </summary>
    [HttpGet(\"usage\")]
    public async Task<IActionResult> GetUsage()
    {
        var currentUsage = await _openAIService.GetCurrentMonthUsageAsync();
        var isWithinBudget = await _openAIService.IsWithinBudgetAsync();
        
        var response = ApiResponse<object>.SuccessResult(new
        {
            currentMonthUsage = currentUsage,
            withinBudget = isWithinBudget,
            month = DateTime.UtcNow.ToString(\"yyyy-MM\")
        }, \"OpenAI usage retrieved successfully\");
        
        return Ok(response);
    }
    
    /// <summary>
    /// Check if user can make OpenAI requests
    /// </summary>
    [HttpGet(\"can-request/{userId:guid}\")]
    public async Task<IActionResult> CanUserRequest(Guid userId)
    {
        var canRequest = await _openAIService.CanUserRequestAsync(userId);
        
        var response = ApiResponse<bool>.SuccessResult(canRequest, \"User request status checked\");
        return Ok(response);
    }
    
    /// <summary>
    /// Generate AI summary for a book
    /// </summary>
    [HttpPost(\"generate-summary/{bookId:guid}\")]
    public async Task<IActionResult> GenerateBookSummary(Guid bookId)
    {
        // Implementation would require book repository
        // This is a placeholder for admin functionality
        return Ok(new { message = \"Summary generation endpoint\" });
    }
}
```

### 9.8 Update Service Registration

#### Update ReadCircle.Api/Extensions/ServiceCollectionExtensions.cs
```csharp
public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
{
    // ... existing code ...
    
    // OpenAI Configuration
    services.Configure<OpenAISettings>(configuration.GetSection(\"OpenAI\"));
    
    // OpenAI Services
    services.AddScoped<IOpenAIService, OpenAIService>();
    services.AddScoped<LLMRecommendationService>();
    
    // Background Services
    services.AddHostedService<OpenAIBudgetMonitorService>();
    
    // ... rest of existing code ...
    
    return services;
}
```

### 9.9 Update appsettings.json with OpenAI Configuration

```json
{
  \"OpenAI\": {
    \"ApiKey\": \"your-openai-api-key-here\",
    \"Model\": \"gpt-4-turbo-preview\",
    \"MaxTokens\": 1000,
    \"Temperature\": 0.7,
    \"MonthlyBudget\": 50.0,
    \"MaxRequestsPerUser\": 10,
    \"RequestCooldown\": \"00:05:00\",
    \"EnableCostTracking\": true,
    \"Organization\": \"\"
  }
}
```

### 9.10 Add Health Check for OpenAI

#### ReadCircle.Infrastructure/HealthChecks/OpenAIHealthCheck.cs
```csharp
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ReadCircle.Core.Interfaces.Services;

namespace ReadCircle.Infrastructure.HealthChecks;

public class OpenAIHealthCheck : IHealthCheck
{
    private readonly IOpenAIService _openAIService;
    
    public OpenAIHealthCheck(IOpenAIService openAIService)
    {
        _openAIService = openAIService;
    }
    
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var isWithinBudget = await _openAIService.IsWithinBudgetAsync();
            var currentUsage = await _openAIService.GetCurrentMonthUsageAsync();
            
            var data = new Dictionary<string, object>
            {
                { \"currentUsage\", currentUsage },
                { \"withinBudget\", isWithinBudget }
            };
            
            if (!isWithinBudget)
            {
                return HealthCheckResult.Degraded(\"OpenAI budget exceeded\", data: data);
            }
            
            return HealthCheckResult.Healthy(\"OpenAI service is available\", data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(\"OpenAI service check failed\", ex);
        }
    }
}
```

## Acceptance Criteria
- [ ] OpenAI API integration working with cost controls
- [ ] LLM-powered recommendations generating relevant suggestions
- [ ] Budget monitoring preventing overspend
- [ ] User rate limiting preventing abuse
- [ ] Caching of LLM responses for cost optimization
- [ ] Fallback mechanisms when LLM unavailable
- [ ] Book matching algorithm finding real books from LLM suggestions
- [ ] Health checks monitoring OpenAI service status
- [ ] Admin endpoints for usage monitoring
- [ ] Error handling and logging for all OpenAI operations

## Next Task
Task 010: Frontend React Application Setup

## Estimated Time
5-6 hours
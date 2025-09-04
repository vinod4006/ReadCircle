using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using ReadCircle.Core.Common;
using ReadCircle.Core.DTOs.Recommendations;
using ReadCircle.Core.Entities;
using ReadCircle.Core.Interfaces.Infrastructure;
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
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are a knowledgeable book recommendation expert. Provide personalized book recommendations based on user preferences and reading history. Return recommendations in the specified JSON format only."),
                new UserChatMessage(prompt)
            };
            
            var options = new ChatCompletionOptions
            {
                Temperature = (float)_settings.Temperature
            };
            
            var response = await _chatClient.CompleteChatAsync(messages, options);
            
            // Track usage (approximate token count since exact usage might not be available)
            var estimatedTokens = EstimateTokens(prompt) + EstimateTokens(response.Value.Content[0].Text);
            var cost = CalculateCost(estimatedTokens);
            await TrackUsageAsync(user.UserId, cost, estimatedTokens);
            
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
            
            var prompt = $"Generate a compelling 2-3 sentence summary for this book:\n\nTitle: {book.Title}\nAuthor: {book.Author}\nDescription: {book.Description}\nGenres: {string.Join(", ", book.Genres)}";
            
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are a literary expert who creates engaging book summaries."),
                new UserChatMessage(prompt)
            };
            
            var response = await _chatClient.CompleteChatAsync(messages, new ChatCompletionOptions
            {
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
            var prompt = $"Extract and return only the literary genres that best describe this book description. Return as a JSON array of strings:\n\n{description}";
            
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are a librarian expert in categorizing books by genre. Return only a JSON array of genre strings."),
                new UserChatMessage(prompt)
            };
            
            var response = await _chatClient.CompleteChatAsync(messages, new ChatCompletionOptions
            {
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
    
    // Legacy method implementations for backward compatibility
    public async Task<string> GenerateBookRecommendationsAsync(Guid userId, int count = 5)
    {
        // Legacy implementation - would need user data to be meaningful
        _logger.LogInformation("Legacy book recommendations requested for user {UserId}", userId);
        return "[]"; // Return empty JSON array
    }
    
    public async Task<string> GenerateBookSummaryAsync(string isbn)
    {
        // Legacy implementation - would need to find book by ISBN first
        _logger.LogInformation("Legacy book summary requested for ISBN {ISBN}", isbn);
        return "Summary not available for legacy ISBN lookup.";
    }
    
    public async Task<decimal> GetRecommendationBudgetUsageAsync()
    {
        return await GetCurrentMonthUsageAsync();
    }
    
    private string BuildRecommendationPrompt(User user, List<Book> userFavorites, List<Review> userReviews, int count)
    {
        var favoriteBooksText = string.Join("\n", userFavorites.Take(10).Select(b => $"- {b.Title} by {b.Author} ({string.Join(", ", b.Genres)})"));
        var reviewsText = string.Join("\n", userReviews.OrderByDescending(r => r.CreatedAt).Take(10).Select(r => $"- {r.Book.Title} ({r.Rating}/5): {r.Text.Substring(0, Math.Min(100, r.Text.Length))}..."));
        
        var prompt = $@"Generate {count} personalized book recommendations for {user.Name}.

User Profile:
- Name: {user.Name}
- Member since: {user.CreatedAt:yyyy-MM-dd}

Favorite Books:
{favoriteBooksText}

Recent Reviews (Rating 1-5):
{reviewsText}

Please recommend {count} books that would appeal to this user based on their preferences. Consider:
1. Similar genres to their favorites
2. Authors they might enjoy
3. Books with themes they've rated highly
4. Current popular books in their preferred genres

Return the response as a JSON array with this exact format:
[
  {{
    ""title"": ""Book Title"",
    ""author"": ""Author Name"",
    ""genres"": [""Genre1"", ""Genre2""],
    ""reason"": ""Why this book is recommended based on user preferences"",
    ""score"": 0.95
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
        var favoriteIds = string.Join(",", favorites.Select(b => b.BookId).OrderBy(id => id));
        var reviewIds = string.Join(",", reviews.Select(r => r.ReviewId).OrderBy(id => id));
        var input = $"{userId}_{favoriteIds}_{reviewIds}_{count}";
        return $"openai:recommendations:{input.GetHashCode()}";
    }
    
    private static int EstimateTokens(string text)
    {
        // Rough estimation: 1 token ? 4 characters for English text
        return Math.Max(1, text.Length / 4);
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
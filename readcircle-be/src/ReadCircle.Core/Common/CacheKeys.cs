namespace ReadCircle.Core.Common;

public static class CacheKeys
{
    // Books
    public const string BookDetails = "book:details:{0}";
    public const string BookSearch = "book:search:{0}:{1}:{2}"; // query:page:filters
    public const string BookGenres = "book:genres";
    public const string TopRatedBooks = "book:top-rated:{0}";
    
    // User
    public const string UserProfile = "user:profile:{0}";
    public const string UserStats = "user:stats:{0}";
    public const string UserFavorites = "user:favorites:{0}:{1}:{2}"; // userId:page:filters
    public const string UserReviews = "user:reviews:{0}";
    
    // Reviews
    public const string BookReviews = "book:reviews:{0}:{1}"; // bookId:page
    public const string ReviewDetails = "review:details:{0}";
    
    // Recommendations
    public const string UserRecommendations = "user:recommendations:{0}:{1}"; // userId:type
    public const string TopRecommendations = "recommendations:top:{0}";
    
    // System
    public const string SystemStats = "system:stats";
    
    // Cache expiration times
    public static class Expiration
    {
        public static readonly TimeSpan Short = TimeSpan.FromMinutes(5);
        public static readonly TimeSpan Medium = TimeSpan.FromMinutes(30);
        public static readonly TimeSpan Long = TimeSpan.FromHours(2);
        public static readonly TimeSpan VeryLong = TimeSpan.FromHours(24);
    }
}
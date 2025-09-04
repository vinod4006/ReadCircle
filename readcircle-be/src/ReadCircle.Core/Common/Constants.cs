namespace ReadCircle.Core.Common;

public static class Constants
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string User = "User";
        public const string Moderator = "Moderator";
    }
    
    public static class Policies
    {
        public const string RequireAdminRole = "RequireAdminRole";
        public const string RequireUserRole = "RequireUserRole";
        public const string RequireModeratorRole = "RequireModeratorRole";
    }
    
    public static class CacheKeys
    {
        public const string UserPrefix = "user:";
        public const string BookPrefix = "book:";
        public const string ReviewPrefix = "review:";
        public const string RecommendationPrefix = "recommendation:";
        
        public static string UserKey(Guid userId) => $"{UserPrefix}{userId}";
        public static string BookKey(Guid bookId) => $"{BookPrefix}{bookId}";
        public static string BookISBNKey(string isbn) => $"{BookPrefix}isbn:{isbn}";
        public static string UserRecommendationsKey(Guid userId) => $"{RecommendationPrefix}user:{userId}";
        public static string BookReviewsKey(Guid bookId) => $"{ReviewPrefix}book:{bookId}";
    }
    
    public static class ValidationMessages
    {
        public const string EmailRequired = "Email is required";
        public const string EmailInvalid = "Email format is invalid";
        public const string PasswordRequired = "Password is required";
        public const string PasswordMinLength = "Password must be at least 8 characters long";
        public const string UsernameRequired = "Username is required";
        public const string UsernameMaxLength = "Username cannot exceed 100 characters";
        public const string BookTitleRequired = "Book title is required";
        public const string BookAuthorRequired = "Book author is required";
        public const string ISBNRequired = "ISBN is required";
        public const string ISBNInvalid = "ISBN format is invalid";
        public const string RatingRequired = "Rating is required";
        public const string RatingRange = "Rating must be between 1 and 5";
    }
    
    public static class ErrorMessages
    {
        public const string UserNotFound = "User not found";
        public const string BookNotFound = "Book not found";
        public const string ReviewNotFound = "Review not found";
        public const string InvalidCredentials = "Invalid email or password";
        public const string EmailAlreadyExists = "Email is already registered";
        public const string UsernameAlreadyExists = "Username is already taken";
        public const string UnauthorizedAccess = "Unauthorized access";
        public const string InvalidToken = "Invalid or expired token";
        public const string BookAlreadyExists = "Book with this ISBN already exists";
        public const string ReviewAlreadyExists = "You have already reviewed this book";
        public const string InternalServerError = "An internal server error occurred";
    }
    
    public static class DefaultValues
    {
        public const int DefaultPageSize = 10;
        public const int MaxPageSize = 100;
        public const int AccessTokenExpirationMinutes = 15;
        public const int RefreshTokenExpirationDays = 7;
        public const int PasswordMinLength = 8;
        public const int UsernameMaxLength = 100;
        public const int EmailMaxLength = 255;
    }
}
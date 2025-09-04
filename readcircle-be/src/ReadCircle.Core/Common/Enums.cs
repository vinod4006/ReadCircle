namespace ReadCircle.Core.Common;

public enum RecommendationType
{
    Collaborative = 1,
    ContentBased = 2,
    Trending = 3,
    Similar = 4,
    PersonalizedAI = 5
}

public enum UserStatus
{
    Active = 1,
    Inactive = 2,
    Banned = 3,
    PendingEmailConfirmation = 4
}

public enum BookGenre
{
    Fiction = 1,
    NonFiction = 2,
    Mystery = 3,
    Romance = 4,
    ScienceFiction = 5,
    Fantasy = 6,
    Biography = 7,
    History = 8,
    SelfHelp = 9,
    Business = 10,
    Technology = 11,
    Travel = 12,
    Cooking = 13,
    Art = 14,
    Sports = 15,
    Health = 16,
    Education = 17,
    Children = 18,
    YoungAdult = 19,
    Poetry = 20,
    Drama = 21,
    Horror = 22,
    Thriller = 23,
    Adventure = 24,
    Crime = 25
}

public enum SortOrder
{
    Ascending = 1,
    Descending = 2
}

public enum BookSortBy
{
    Title = 1,
    Author = 2,
    PublishedDate = 3,
    AverageRating = 4,
    ReviewCount = 5,
    CreatedAt = 6
}

public enum ReviewSortBy
{
    CreatedAt = 1,
    Rating = 2,
    UpdatedAt = 3
}
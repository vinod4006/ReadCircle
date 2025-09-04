using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.DTOs.Favorites;

public class FavoritesRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than 0")]
    public int Page { get; set; } = 1;
    
    [Range(1, 50, ErrorMessage = "Page size must be between 1 and 50")]
    public int PageSize { get; set; } = 20;
    
    public string[]? Genres { get; set; }
    
    public FavoritesSortBy SortBy { get; set; } = FavoritesSortBy.FavoritedAt;
    
    public SortDirection SortDirection { get; set; } = SortDirection.Descending;
}

public enum FavoritesSortBy
{
    FavoritedAt,
    Title,
    Author,
    Rating,
    PublishedYear
}

public enum SortDirection
{
    Ascending,
    Descending
}
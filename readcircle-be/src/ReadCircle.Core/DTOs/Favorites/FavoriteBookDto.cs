using ReadCircle.Core.DTOs.Books;

namespace ReadCircle.Core.DTOs.Favorites;

public class FavoriteBookDto : BookDto
{
    public DateTime FavoritedAt { get; set; }
    public bool HasUserReview { get; set; }
    public int? UserRating { get; set; }
}
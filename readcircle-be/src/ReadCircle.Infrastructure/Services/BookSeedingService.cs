using ReadCircle.Core.Entities;
using ReadCircle.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ReadCircle.Infrastructure.Services;

public class BookSeedingService
{
    private readonly ReadCircleDbContext _context;
    
    public BookSeedingService(ReadCircleDbContext context)
    {
        _context = context;
    }
    
    public async Task SeedBooksAsync()
    {
        if (await _context.Books.AnyAsync())
        {
            return; // Books already seeded
        }
        
        var books = new List<Book>
        {
            new Book
            {
                Title = "To Kill a Mockingbird",
                Author = "Harper Lee",
                Description = "A classic American novel about racial injustice and childhood innocence in the Deep South.",
                Genres = new[] { "Fiction", "Classic", "Drama" },
                PublishedYear = 1960,
                CoverImageUrl = "https://images.unsplash.com/photo-1544947950-fa07a98d237f?w=400"
            },
            new Book
            {
                Title = "1984",
                Author = "George Orwell",
                Description = "A dystopian social science fiction novel about totalitarian control and surveillance.",
                Genres = new[] { "Fiction", "Dystopian", "Science Fiction" },
                PublishedYear = 1949,
                CoverImageUrl = "https://images.unsplash.com/photo-1495640388908-05fa85288e61?w=400"
            },
            new Book
            {
                Title = "Pride and Prejudice",
                Author = "Jane Austen",
                Description = "A romantic novel about manners, upbringing, morality, and marriage in Georgian England.",
                Genres = new[] { "Fiction", "Romance", "Classic" },
                PublishedYear = 1813,
                CoverImageUrl = "https://images.unsplash.com/photo-1512820790803-83ca734da794?w=400"
            },
            new Book
            {
                Title = "The Great Gatsby",
                Author = "F. Scott Fitzgerald",
                Description = "A classic American novel set in the Jazz Age about the American Dream.",
                Genres = new[] { "Fiction", "Classic", "American Literature" },
                PublishedYear = 1925,
                CoverImageUrl = "https://images.unsplash.com/photo-1481627834876-b7833e8f5570?w=400"
            },
            new Book
            {
                Title = "Dune",
                Author = "Frank Herbert",
                Description = "Epic science fiction novel set in the distant future amidst a feudal interstellar society.",
                Genres = new[] { "Science Fiction", "Fantasy", "Adventure" },
                PublishedYear = 1965,
                CoverImageUrl = "https://images.unsplash.com/photo-1506905925346-21bda4d32df4?w=400"
            },
            new Book
            {
                Title = "The Hobbit",
                Author = "J.R.R. Tolkien",
                Description = "A children's fantasy novel about the adventures of hobbit Bilbo Baggins.",
                Genres = new[] { "Fantasy", "Adventure", "Children's Literature" },
                PublishedYear = 1937,
                CoverImageUrl = "https://images.unsplash.com/photo-1578662996442-48f60103fc96?w=400"
            },
            new Book
            {
                Title = "Harry Potter and the Philosopher's Stone",
                Author = "J.K. Rowling",
                Description = "The first novel in the Harry Potter series about a young wizard's adventures.",
                Genres = new[] { "Fantasy", "Young Adult", "Adventure" },
                PublishedYear = 1997,
                CoverImageUrl = "https://images.unsplash.com/photo-1621351183012-e2f9972dd9bf?w=400"
            },
            new Book
            {
                Title = "The Catcher in the Rye",
                Author = "J.D. Salinger",
                Description = "A controversial coming-of-age novel about teenage rebellion and alienation.",
                Genres = new[] { "Fiction", "Coming of Age", "Classic" },
                PublishedYear = 1951,
                CoverImageUrl = "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=400"
            },
            new Book
            {
                Title = "Lord of the Flies",
                Author = "William Golding",
                Description = "A novel about a group of British boys stranded on an uninhabited island.",
                Genres = new[] { "Fiction", "Classic", "Psychological Fiction" },
                PublishedYear = 1954,
                CoverImageUrl = "https://images.unsplash.com/photo-1519904981063-b0cf448d479e?w=400"
            },
            new Book
            {
                Title = "Brave New World",
                Author = "Aldous Huxley",
                Description = "A dystopian novel about a technologically advanced society and its social implications.",
                Genres = new[] { "Fiction", "Dystopian", "Science Fiction" },
                PublishedYear = 1932,
                CoverImageUrl = "https://images.unsplash.com/photo-1474932430478-367dbb6832c1?w=400"
            }
        };
        
        // Add more books to reach ~50-100 for better testing
        var additionalBooks = GenerateAdditionalBooks(40);
        books.AddRange(additionalBooks);
        
        await _context.Books.AddRangeAsync(books);
        await _context.SaveChangesAsync();
    }
    
    private List<Book> GenerateAdditionalBooks(int count)
    {
        var genres = new[]
        {
            "Fiction", "Non-Fiction", "Mystery", "Thriller", "Romance", "Science Fiction",
            "Fantasy", "Biography", "History", "Philosophy", "Psychology", "Self-Help",
            "Business", "Technology", "Health", "Travel", "Art", "Music", "Sports"
        };
        
        var authors = new[]
        {
            "Margaret Atwood", "Stephen King", "Agatha Christie", "Isaac Asimov",
            "Toni Morrison", "Ernest Hemingway", "Virginia Woolf", "Mark Twain",
            "Charles Dickens", "Leo Tolstoy", "Fyodor Dostoevsky", "Gabriel García Márquez",
            "Maya Angelou", "James Joyce", "Kurt Vonnegut", "Ray Bradbury"
        };
        
        var books = new List<Book>();
        var random = new Random(42); // Fixed seed for reproducible results
        
        for (int i = 0; i < count; i++)
        {
            var author = authors[random.Next(authors.Length)];
            var bookGenres = genres.OrderBy(x => random.Next()).Take(random.Next(1, 4)).ToArray();
            var year = random.Next(1900, 2024);
            
            books.Add(new Book
            {
                Title = $"Sample Book {i + 1}",
                Author = author,
                Description = $"A fascinating {bookGenres[0].ToLower()} book by {author} exploring themes of {string.Join(", ", bookGenres.Take(2).Select(g => g.ToLower()))}.",
                Genres = bookGenres,
                PublishedYear = year,
                CoverImageUrl = $"https://images.unsplash.com/photo-{1500000000000 + i}?w=400"
            });
        }
        
        return books;
    }
}
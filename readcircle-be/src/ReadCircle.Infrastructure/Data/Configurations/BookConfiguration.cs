using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReadCircle.Core.Entities;

namespace ReadCircle.Infrastructure.Data.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("books");
        
        builder.HasKey(x => x.BookId);
        builder.Property(x => x.BookId).HasColumnName("book_id");
        
        builder.Property(x => x.Title).HasColumnName("title").IsRequired().HasMaxLength(500);
        builder.Property(x => x.Author).HasColumnName("author").IsRequired().HasMaxLength(300);
        builder.Property(x => x.Description).HasColumnName("description");
        builder.Property(x => x.CoverImageUrl).HasColumnName("cover_image_url").HasMaxLength(1000);
        
        builder.Property(x => x.Genres).HasColumnName("genres").HasDefaultValue(new string[] { });
        builder.Property(x => x.PublishedYear).HasColumnName("published_year");
        
        builder.Property(x => x.AverageRating).HasColumnName("average_rating").HasPrecision(3, 1).HasDefaultValue(0);
        builder.Property(x => x.TotalReviews).HasColumnName("total_reviews").HasDefaultValue(0);
        
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
        
        // Indexes
        builder.HasIndex(x => x.Title).HasDatabaseName("idx_books_title");
        builder.HasIndex(x => x.Author).HasDatabaseName("idx_books_author");
        builder.HasIndex(x => new { x.AverageRating, x.TotalReviews }).HasDatabaseName("idx_books_rating_reviews");
    }
}
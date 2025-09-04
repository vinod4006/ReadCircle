using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReadCircle.Core.Entities;

namespace ReadCircle.Infrastructure.Data.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("reviews");

        builder.HasKey(r => r.ReviewId);
        builder.Property(r => r.ReviewId).HasColumnName("review_id");

        builder.Property(r => r.BookId).HasColumnName("book_id").IsRequired();
        builder.Property(r => r.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(r => r.Text).HasColumnName("text").IsRequired();
        builder.Property(r => r.Rating).HasColumnName("rating").IsRequired();
        builder.Property(r => r.DeletedAt).HasColumnName("deleted_at");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("CURRENT_TIMESTAMP");

        // Unique constraint: One review per user per book
        builder.HasIndex(r => new { r.BookId, r.UserId }).IsUnique();

        // Performance indexes
        builder.HasIndex(r => r.BookId).HasDatabaseName("idx_reviews_book_id").HasFilter("deleted_at IS NULL");
        builder.HasIndex(r => r.UserId).HasDatabaseName("idx_reviews_user_id").HasFilter("deleted_at IS NULL");
        builder.HasIndex(r => r.CreatedAt).HasDatabaseName("idx_reviews_created_at").HasFilter("deleted_at IS NULL");

        builder.HasOne(r => r.Book)
            .WithMany(b => b.Reviews)
            .HasForeignKey(r => r.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.User)
            .WithMany(u => u.Reviews)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
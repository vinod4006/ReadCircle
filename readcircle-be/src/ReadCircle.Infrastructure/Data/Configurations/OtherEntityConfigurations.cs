using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReadCircle.Core.Entities;

namespace ReadCircle.Infrastructure.Data.Configurations;

public class UserFavoriteConfiguration : IEntityTypeConfiguration<UserFavorite>
{
    public void Configure(EntityTypeBuilder<UserFavorite> builder)
    {
        builder.ToTable("user_favorites");
        builder.HasKey(uf => new { uf.UserId, uf.BookId });

        builder.Property(uf => uf.UserId).HasColumnName("user_id");
        builder.Property(uf => uf.BookId).HasColumnName("book_id");
        builder.Property(uf => uf.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(uf => uf.UserId).HasDatabaseName("idx_user_favorites_user_id");

        builder.HasOne(uf => uf.User)
            .WithMany(u => u.Favorites)
            .HasForeignKey(uf => uf.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(uf => uf.Book)
            .WithMany(b => b.Favorites)
            .HasForeignKey(uf => uf.BookId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RecommendationConfiguration : IEntityTypeConfiguration<Recommendation>
{
    public void Configure(EntityTypeBuilder<Recommendation> builder)
    {
        builder.ToTable("recommendations");
        builder.HasKey(r => new { r.UserId, r.BookId, r.RecommendationType });

        builder.Property(r => r.UserId).HasColumnName("user_id");
        builder.Property(r => r.BookId).HasColumnName("book_id");
        builder.Property(r => r.RecommendationType).HasColumnName("recommendation_type").HasMaxLength(50);
        builder.Property(r => r.Score).HasColumnName("score").HasPrecision(5, 4);
        builder.Property(r => r.GeneratedAt).HasColumnName("generated_at").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(r => new { r.UserId, r.RecommendationType }).HasDatabaseName("idx_recommendations_user_type");

        builder.HasOne(r => r.User)
            .WithMany(u => u.Recommendations)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Book)
            .WithMany(b => b.Recommendations)
            .HasForeignKey(r => r.BookId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(rt => rt.TokenId);

        builder.Property(rt => rt.TokenId).HasColumnName("token_id");
        builder.Property(rt => rt.UserId).HasColumnName("user_id");
        builder.Property(rt => rt.TokenHash).HasColumnName("token_hash").HasMaxLength(255);
        builder.Property(rt => rt.ExpiresAt).HasColumnName("expires_at");
        builder.Property(rt => rt.IsRevoked).HasColumnName("is_revoked").HasDefaultValue(false);
        builder.Property(rt => rt.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(rt => rt.TokenHash).IsUnique();
        builder.HasIndex(rt => rt.UserId);
        builder.HasIndex(rt => rt.ExpiresAt);

        builder.HasOne(rt => rt.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
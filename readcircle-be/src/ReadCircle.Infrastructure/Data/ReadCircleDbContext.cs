using Microsoft.EntityFrameworkCore;
using ReadCircle.Core.Entities;
using ReadCircle.Infrastructure.Data.Configurations;

namespace ReadCircle.Infrastructure.Data;

public class ReadCircleDbContext : DbContext
{
    public ReadCircleDbContext(DbContextOptions<ReadCircleDbContext> options) : base(options)
    {
    }
    
    public DbSet<User> Users => Set<User>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<UserFavorite> UserFavorites => Set<UserFavorite>();
    public DbSet<Recommendation> Recommendations => Set<Recommendation>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Apply configurations
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new BookConfiguration());
        modelBuilder.ApplyConfiguration(new ReviewConfiguration());
        
        // Configure UserFavorite
        modelBuilder.Entity<UserFavorite>(entity =>
        {
            entity.ToTable("user_favorites");
            entity.HasKey(x => new { x.UserId, x.BookId });
            
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.BookId).HasColumnName("book_id");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            entity.HasOne(x => x.User)
                .WithMany(x => x.Favorites)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(x => x.Book)
                .WithMany(x => x.Favorites)
                .HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(x => x.UserId).HasDatabaseName("idx_user_favorites_user_id");
        });
        
        // Configure Recommendation
        modelBuilder.Entity<Recommendation>(entity =>
        {
            entity.ToTable("recommendations");
            entity.HasKey(x => new { x.UserId, x.BookId, x.RecommendationType });
            
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.BookId).HasColumnName("book_id");
            entity.Property(x => x.RecommendationType).HasColumnName("recommendation_type").HasMaxLength(50);
            entity.Property(x => x.Score).HasColumnName("score").HasPrecision(5, 4);
            entity.Property(x => x.GeneratedAt).HasColumnName("generated_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            entity.HasOne(x => x.User)
                .WithMany(x => x.Recommendations)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(x => x.Book)
                .WithMany(x => x.Recommendations)
                .HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(x => new { x.UserId, x.RecommendationType }).HasDatabaseName("idx_recommendations_user_type");
        });
        
        // Configure RefreshToken
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens");
            entity.HasKey(x => x.TokenId);
            
            entity.Property(x => x.TokenId).HasColumnName("token_id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(255);
            entity.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            entity.Property(x => x.IsRevoked).HasColumnName("is_revoked").HasDefaultValue(false);
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            entity.HasOne(x => x.User)
                .WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
    
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return await base.SaveChangesAsync(cancellationToken);
    }
    
    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }
    
    private void UpdateTimestamps()
    {
        var entities = ChangeTracker.Entries()
            .Where(x => x.Entity is User || x.Entity is Book || x.Entity is Review)
            .Where(x => x.State == EntityState.Modified);
            
        foreach (var entity in entities)
        {
            if (entity.Entity.GetType().GetProperty("UpdatedAt") != null)
            {
                entity.Property("UpdatedAt").CurrentValue = DateTime.UtcNow;
            }
        }
    }
}
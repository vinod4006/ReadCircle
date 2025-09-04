# Task 002: Database Setup & Entity Framework Configuration

## Objective
Set up PostgreSQL database with Entity Framework Core, create domain entities, and configure database context.

## Prerequisites
- Task 001 completed
- PostgreSQL server running and accessible
- Connection string configured in appsettings.json

## Tasks

### 2.1 Create Domain Entities

#### ReadCircle.Core/Entities/User.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.Entities;

public class User
{
    public Guid UserId { get; set; } = Guid.NewGuid();
    
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    public virtual ICollection<UserFavorite> Favorites { get; set; } = new List<UserFavorite>();
    public virtual ICollection<Recommendation> Recommendations { get; set; } = new List<Recommendation>();
    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
```

#### ReadCircle.Core/Entities/Book.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.Entities;

public class Book
{
    public Guid BookId { get; set; } = Guid.NewGuid();
    
    [Required]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(300)]
    public string Author { get; set; } = string.Empty;
    
    public string? Description { get; set; }
    
    [MaxLength(1000)]
    public string? CoverImageUrl { get; set; }
    
    public string[] Genres { get; set; } = Array.Empty<string>();
    
    public int? PublishedYear { get; set; }
    
    [Range(0, 5)]
    public decimal AverageRating { get; set; } = 0;
    
    public int TotalReviews { get; set; } = 0;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    public virtual ICollection<UserFavorite> Favorites { get; set; } = new List<UserFavorite>();
    public virtual ICollection<Recommendation> Recommendations { get; set; } = new List<Recommendation>();
}
```

#### ReadCircle.Core/Entities/Review.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.Entities;

public class Review
{
    public Guid ReviewId { get; set; } = Guid.NewGuid();
    
    [Required]
    public Guid BookId { get; set; }
    
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    public string Text { get; set; } = string.Empty;
    
    [Required]
    [Range(1, 5)]
    public int Rating { get; set; }
    
    public DateTime? DeletedAt { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual Book Book { get; set; } = null!;
    public virtual User User { get; set; } = null!;
}
```

#### ReadCircle.Core/Entities/UserFavorite.cs
```csharp
namespace ReadCircle.Core.Entities;

public class UserFavorite
{
    public Guid UserId { get; set; }
    public Guid BookId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Book Book { get; set; } = null!;
}
```

#### ReadCircle.Core/Entities/Recommendation.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.Entities;

public class Recommendation
{
    public Guid UserId { get; set; }
    public Guid BookId { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string RecommendationType { get; set; } = string.Empty;
    
    [Range(0, 1)]
    public decimal Score { get; set; }
    
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Book Book { get; set; } = null!;
}
```

#### ReadCircle.Core/Entities/RefreshToken.cs
```csharp
using System.ComponentModel.DataAnnotations;

namespace ReadCircle.Core.Entities;

public class RefreshToken
{
    public Guid TokenId { get; set; } = Guid.NewGuid();
    
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    [MaxLength(255)]
    public string TokenHash { get; set; } = string.Empty;
    
    public DateTime ExpiresAt { get; set; }
    
    public bool IsRevoked { get; set; } = false;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
}
```

### 2.2 Create Entity Configurations

#### ReadCircle.Infrastructure/Data/Configurations/UserConfiguration.cs
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReadCircle.Core.Entities;

namespace ReadCircle.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.UserId).HasColumnName("user_id");
        
        builder.Property(x => x.Email).HasColumnName("email").IsRequired().HasMaxLength(255);
        builder.HasIndex(x => x.Email).IsUnique();
        
        builder.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired().HasMaxLength(255);
        builder.Property(x => x.Name).HasColumnName("name").IsRequired().HasMaxLength(100);
        builder.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}
```

#### ReadCircle.Infrastructure/Data/Configurations/BookConfiguration.cs
```csharp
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
```

#### ReadCircle.Infrastructure/Data/Configurations/ReviewConfiguration.cs
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReadCircle.Core.Entities;

namespace ReadCircle.Infrastructure.Data.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("reviews");
        
        builder.HasKey(x => x.ReviewId);
        builder.Property(x => x.ReviewId).HasColumnName("review_id");
        
        builder.Property(x => x.BookId).HasColumnName("book_id").IsRequired();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.Text).HasColumnName("text").IsRequired();
        builder.Property(x => x.Rating).HasColumnName("rating").IsRequired();
        builder.Property(x => x.DeletedAt).HasColumnName("deleted_at");
        
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
        
        // Relationships
        builder.HasOne(x => x.Book)
            .WithMany(x => x.Reviews)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.HasOne(x => x.User)
            .WithMany(x => x.Reviews)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        
        // Unique constraint: one review per user per book
        builder.HasIndex(x => new { x.BookId, x.UserId }).IsUnique();
        
        // Performance indexes
        builder.HasIndex(x => x.BookId).HasDatabaseName("idx_reviews_book_id").HasFilter("deleted_at IS NULL");
        builder.HasIndex(x => x.UserId).HasDatabaseName("idx_reviews_user_id").HasFilter("deleted_at IS NULL");
        builder.HasIndex(x => x.CreatedAt).HasDatabaseName("idx_reviews_created_at").HasFilter("deleted_at IS NULL");
    }
}
```

### 2.3 Create Database Context

#### ReadCircle.Infrastructure/Data/ReadCircleDbContext.cs
```csharp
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
```

### 2.4 Configure Services

#### ReadCircle.Api/Extensions/ServiceCollectionExtensions.cs
```csharp
using Microsoft.EntityFrameworkCore;
using ReadCircle.Infrastructure.Data;

namespace ReadCircle.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<ReadCircleDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
        
        // Health checks
        services.AddHealthChecks()
            .AddNpgSql(configuration.GetConnectionString("DefaultConnection")!, name: "postgresql");
        
        return services;
    }
    
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Add application services here
        return services;
    }
}
```

### 2.5 Create and Apply Initial Migration

```bash
# Navigate to the API project directory
cd ReadCircle.Api

# Create initial migration
dotnet ef migrations add InitialCreate --project ../ReadCircle.Infrastructure --startup-project .

# Update database
dotnet ef database update --project ../ReadCircle.Infrastructure --startup-project .
```

### 2.6 Add PostgreSQL Full-Text Search Support

Create a custom migration for search vector:

```bash
dotnet ef migrations add AddSearchVector --project ../ReadCircle.Infrastructure --startup-project .
```

Edit the migration file to include:
```csharp
migrationBuilder.Sql(@"
    ALTER TABLE books ADD COLUMN search_vector tsvector;
    
    CREATE INDEX idx_books_search_vector ON books USING gin(search_vector);
    CREATE INDEX idx_books_genres ON books USING gin(genres);
    
    CREATE OR REPLACE FUNCTION update_book_search_vector() 
    RETURNS TRIGGER AS $$
    BEGIN
        NEW.search_vector := setweight(to_tsvector('english', NEW.title), 'A') ||
                            setweight(to_tsvector('english', NEW.author), 'B') ||
                            setweight(to_tsvector('english', COALESCE(NEW.description, '')), 'C');
        RETURN NEW;
    END;
    $$ LANGUAGE plpgsql;
    
    CREATE TRIGGER update_books_search_vector 
        BEFORE INSERT OR UPDATE ON books 
        FOR EACH ROW EXECUTE FUNCTION update_book_search_vector();
");
```

Then apply the migration:
```bash
dotnet ef database update --project ../ReadCircle.Infrastructure --startup-project .
```

## Acceptance Criteria
- [ ] All domain entities created with proper attributes
- [ ] Entity configurations set up with correct mappings
- [ ] Database context configured with all DbSets
- [ ] Initial migration created and applied successfully
- [ ] Database schema matches technical specifications
- [ ] Full-text search support added for books
- [ ] All indexes created as specified
- [ ] Health checks configured for database

## Next Task
Task 003: Authentication & JWT Implementation

## Estimated Time
3-4 hours
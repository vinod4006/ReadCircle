using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReadCircle.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchVector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                DROP TRIGGER IF EXISTS update_books_search_vector ON books;
                DROP FUNCTION IF EXISTS update_book_search_vector();
                DROP INDEX IF EXISTS idx_books_genres;
                DROP INDEX IF EXISTS idx_books_search_vector;
                ALTER TABLE books DROP COLUMN IF EXISTS search_vector;
            ");
        }
    }
}

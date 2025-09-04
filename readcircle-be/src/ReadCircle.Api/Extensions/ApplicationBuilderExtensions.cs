using ReadCircle.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ReadCircle.Api.Extensions;

public static class ApplicationBuilderExtensions
{
    public static async Task<IApplicationBuilder> UseDatabaseMigrationAsync(this IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReadCircleDbContext>();
        await context.Database.MigrateAsync();
        return app;
    }
}
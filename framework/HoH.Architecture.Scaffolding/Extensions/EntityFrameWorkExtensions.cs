using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HoH.Architecture.scaffolding.Extensions
{
    public static class EntityFrameWorkExtensions
    {
        /// <summary>
        /// Applies pending migrations, or creates the schema when the context has no migrations.
        /// Does nothing when <typeparamref name="TDb"/> is not registered.
        /// </summary>
        public static void CreateDatabaseRunMigrations<TDb>(this IApplicationBuilder app) where TDb : DbContext
        {
            app.ApplicationServices.CreateDatabaseRunMigrations<TDb>();
        }

        public static void CreateDatabaseRunMigrations<TDb>(this IServiceProvider serviceProvider) where TDb : DbContext
        {
            using var serviceScope = serviceProvider.GetRequiredService<IServiceScopeFactory>().CreateScope();
            var dbContext = serviceScope.ServiceProvider.GetService<TDb>();
            if (dbContext == null)
            {
                return;
            }

            if (dbContext.Database.IsRelational() && dbContext.Database.GetMigrations().Any())
            {
                dbContext.Database.Migrate();
                return;
            }

            dbContext.Database.EnsureCreated();
        }
    }
}

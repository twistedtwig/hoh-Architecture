using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.Shared.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HoH.Architecture.scaffolding.Extensions
{
    public static class ScaffoldingBuilderExtensions
    {
        public static IApplicationBuilder UseHohArchitecture(this IApplicationBuilder app)
        {
            var options = app.ApplicationServices.GetService<IOptions<HohArchitectureOptions>>()?.Value
                ?? HohArchitectureOptions.Default;

            if (options.RunLoggingMigrationsOnStartup)
            {
                app.CreateDatabaseRunMigrations<LoggingDbContext>();
            }

            return app;
        }
    }
}

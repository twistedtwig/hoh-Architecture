using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.scaffolding.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace HoH.Architecture.Tests.Scaffolding;

public class ScaffoldingBuilderExtensionsTests
{
    [Test]
    public void UseHohArchitecture_GivenRunLoggingMigrationsOnStartupFalse_DoesNotTouchLoggingDatabase()
    {
        var applicationBuilder = CreateApplicationBuilder(runLoggingMigrationsOnStartup: false);

        Should.NotThrow(() => applicationBuilder.UseHohArchitecture());
    }

    [Test]
    public void UseHohArchitecture_GivenRunLoggingMigrationsOnStartupTrue_ResolvesLoggingDatabase()
    {
        var applicationBuilder = CreateApplicationBuilder(runLoggingMigrationsOnStartup: true);

        Should.Throw<InvalidOperationException>(() => applicationBuilder.UseHohArchitecture()).Message.ShouldBe("logging database resolved");
    }

    [Test]
    public void UseHohArchitecture_GivenNoLoggingDatabaseRegistered_DoesNotThrow()
    {
        var services = new ServiceCollection();
        services.AddHohArchitecture();
        var applicationBuilder = new ApplicationBuilder(services.BuildServiceProvider());

        Should.NotThrow(() => applicationBuilder.UseHohArchitecture());
    }

    private static ApplicationBuilder CreateApplicationBuilder(bool runLoggingMigrationsOnStartup)
    {
        var services = new ServiceCollection();
        services.AddHohArchitecture(options => options.RunLoggingMigrationsOnStartup = runLoggingMigrationsOnStartup);
        services.AddScoped<LoggingDbContext>(_ => throw new InvalidOperationException("logging database resolved"));

        return new ApplicationBuilder(services.BuildServiceProvider());
    }
}

using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Context;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Replay;
using HoH.Architecture.CQRS.Shared.QueryCommandHandling;
using HoH.Architecture.scaffolding.Extensions;
using HoH.Architecture.Shared.Configuration;
using HoH.Architecture.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace HoH.Architecture.Tests.Scaffolding;

public class ScaffoldingServicesExtensionsTests
{
    [TestCase(ServiceLifetime.Scoped)]
    [TestCase(ServiceLifetime.Singleton)]
    [TestCase(ServiceLifetime.Transient)]
    public void RegisterCommandHandlers_GivenLifetime_RegistersHandlerWithLifetime(ServiceLifetime lifetime)
    {
        var services = new ServiceCollection();

        services.RegisterCommandHandlers(lifetime, typeof(RegisterUserCommandHandler).Assembly);

        var descriptor = services.ShouldHaveSingleItem();
        descriptor.ServiceType.ShouldBe(typeof(ICommandHandler<RegisterUserCommand>));
        descriptor.ImplementationType.ShouldBe(typeof(RegisterUserCommandHandler));
        descriptor.Lifetime.ShouldBe(lifetime);
    }

    [Test]
    public void RegisterQueryHandlers_GivenHandlerWithOtherInterfaces_RegistersOnlyHandlerInterface()
    {
        var services = new ServiceCollection();

        services.RegisterQueryHandlers(ServiceLifetime.Scoped, typeof(GetUserQueryHandler).Assembly);

        var descriptor = services.ShouldHaveSingleItem();
        descriptor.ServiceType.ShouldBe(typeof(IQueryHandler<GetUserQuery, UserDto>));
        services.ShouldNotContain(serviceDescriptor => serviceDescriptor.ServiceType == typeof(IDisposable));
    }

    [Test]
    public void RegisterCommandHandlers_GivenAbstractHandler_DoesNotRegisterIt()
    {
        var services = new ServiceCollection();

        services.RegisterCommandHandlers(ServiceLifetime.Scoped, typeof(AbstractCommandHandler).Assembly);

        services.ShouldNotContain(serviceDescriptor => serviceDescriptor.ServiceType == typeof(ICommandHandler<LoginCommand>));
    }

    [Test]
    public void RegisterCommandHandlers_GivenRegisteredHandlers_ResolvesThroughExecutor()
    {
        var services = new ServiceCollection();
        services.AddHohArchitecture();
        services.RegisterCommandHandlers(ServiceLifetime.Scoped, typeof(RegisterUserCommandHandler).Assembly);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var result = scope.ServiceProvider.GetRequiredService<IQueryCommandExecutor>()
            .ExecuteCommandAsync(new RegisterUserCommand()).GetAwaiter().GetResult();

        result.Success.ShouldBeTrue();
    }

    [Test]
    public void AddHohArchitecture_GivenUseServiceCollection_RegistersExecutorLocatorAndReplayer()
    {
        var services = new ServiceCollection();

        services.AddHohArchitecture();

        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IQueryCommandExecutor));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IQueryCommandLocator));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(ICommandReplayer));
    }

    [Test]
    public void AddHohArchitecture_GivenOptionsAction_AppliesAllValuesToOptions()
    {
        var services = new ServiceCollection();

        services.AddHohArchitecture(options =>
        {
            options.CommandQueryLoggingConnectionString = "Server=test";
            options.EnableSensitiveDataLogging = true;
            options.RunLoggingMigrationsOnStartup = false;
        });

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<HohArchitectureOptions>>().Value;
        options.CommandQueryLoggingConnectionString.ShouldBe("Server=test");
        options.EnableSensitiveDataLogging.ShouldBeTrue();
        options.RunLoggingMigrationsOnStartup.ShouldBeFalse();
    }

    [TestCase(true)]
    [TestCase(false)]
    public void AddHohArchitecture_GivenBindingRegistered_BindingOverridesAction(bool bindingRegisteredFirst)
    {
        var services = new ServiceCollection();
        if (bindingRegisteredFirst)
        {
            services.Configure<HohArchitectureOptions>(options => options.RunLoggingMigrationsOnStartup = true);
        }

        services.AddHohArchitecture(options => options.RunLoggingMigrationsOnStartup = false);

        if (!bindingRegisteredFirst)
        {
            services.Configure<HohArchitectureOptions>(options => options.RunLoggingMigrationsOnStartup = true);
        }

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IOptions<HohArchitectureOptions>>().Value.RunLoggingMigrationsOnStartup.ShouldBeTrue();
    }

    [Test]
    public void AddHohArchitecture_GivenNoOptions_RunsLoggingMigrationsOnStartupByDefault()
    {
        var services = new ServiceCollection();

        services.AddHohArchitecture();

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IOptions<HohArchitectureOptions>>().Value.RunLoggingMigrationsOnStartup.ShouldBeTrue();
    }

    [Test]
    public void AddCommandQueryContextProvider_GivenProvider_ResolvesProviderAndExecutorStillResolves()
    {
        var services = new ServiceCollection();
        services.AddHohArchitecture();

        services.AddCommandQueryContextProvider<StaticContextProvider>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ICommandQueryContextProvider>().ShouldBeOfType<StaticContextProvider>();
        scope.ServiceProvider.GetRequiredService<IQueryCommandExecutor>().ShouldNotBeNull();
    }

    private sealed class StaticContextProvider : ICommandQueryContextProvider
    {
        public CommandQueryContext GetContext()
        {
            return new CommandQueryContext { ActorId = "static" };
        }
    }
}

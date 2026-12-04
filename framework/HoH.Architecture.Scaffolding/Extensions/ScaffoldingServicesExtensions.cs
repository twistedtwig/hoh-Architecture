using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using HoH.Architecture.CQRS.Context;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.CQRS.Replay;
using HoH.Architecture.CQRS.Shared.QueryCommandHandling;
using HoH.Architecture.Shared.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace HoH.Architecture.scaffolding.Extensions
{
    public static class ScaffoldingServicesExtensions
    {
        public static IServiceCollection RegisterQueryHandlers(this IServiceCollection services, ServiceLifetime lifetime, params Assembly[] assemblies)
        {
            AssemblyHelpers.RegisterQueryHandlers(services, lifetime, assemblies);

            return services;
        }

        public static IServiceCollection RegisterCommandHandlers(this IServiceCollection services, ServiceLifetime lifetime, params Assembly[] assemblies)
        {
            AssemblyHelpers.RegisterCommandHandlers(services, lifetime, assemblies);

            return services;
        }

        public static IServiceCollection AddCommandQueryContextProvider<T>(this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped)
            where T : class, ICommandQueryContextProvider
        {
            services.Replace(new ServiceDescriptor(typeof(ICommandQueryContextProvider), typeof(T), lifetime));

            return services;
        }

        public static IServiceCollection AddHohArchitecture(this IServiceCollection services)
        {
            return AddHohArchitecture(services, null);
        }

        public static IServiceCollection AddHohArchitecture(this IServiceCollection services, Action<HohArchitectureOptions>? configureOptions)
        {
            SetupHohArchitectureOptions(services, configureOptions);

            return services;
        }

        public static IServiceCollection AddHohArchitecture<TL, TDb>(
            this IServiceCollection services,
            Action<HohArchitectureOptions>? configureOptions,
            ServiceLifetime lifetime = ServiceLifetime.Scoped)
            where TDb : DbContext
            where TL : class, ICommandQueryLogging
        {
            SetupHohArchitectureOptions(services, configureOptions);
            RegisterCommandQueryLogging<TL>(services, lifetime);

            services.AddDbContext<TDb>((serviceProvider, builder) =>
            {
                var hohOptions = serviceProvider.GetRequiredService<IOptions<HohArchitectureOptions>>();
                builder.UseSqlServer(hohOptions.Value.CommandQueryLoggingConnectionString);
                builder.EnableSensitiveDataLogging(hohOptions.Value.EnableSensitiveDataLogging);
            });

            return services;
        }

        private static void SetupHohArchitectureOptions(IServiceCollection services, Action<HohArchitectureOptions>? configureOptions)
        {
            var options = HohArchitectureOptions.Default;
            configureOptions?.Invoke(options);

            /*
             * The action supplied here is applied first, regardless of registration order,
             * so any bindings (configuration sections, custom configuration sources) override it.
             */
            services.AddOptions<HohArchitectureOptions>();
            if (configureOptions != null)
            {
                services.Insert(0, ServiceDescriptor.Singleton<IConfigureOptions<HohArchitectureOptions>>(
                    new ConfigureOptions<HohArchitectureOptions>(configureOptions)));
            }

            if (options.UseServiceCollection.HasValue && options.UseServiceCollection.Value)
            {
                services.TryAddScoped<IQueryCommandExecutor, CommandQueryExecutor>();
                services.TryAddScoped<IQueryCommandLocator, ServiceProviderQueryCommandLocator>();
                services.TryAddScoped<ICommandReplayer, CommandReplayer>();
            }
        }

        private static void RegisterCommandQueryLogging<T>(IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped)
            where T : class, ICommandQueryLogging
        {
            switch (lifetime)
            {
                case ServiceLifetime.Singleton:
                    services.AddSingleton<ICommandQueryLogging, T>();
                    break;

                case ServiceLifetime.Scoped:
                    services.AddScoped<ICommandQueryLogging, T>();
                    break;

                case ServiceLifetime.Transient:
                    services.AddTransient<ICommandQueryLogging, T>();
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, null);
            }
        }
    }
}

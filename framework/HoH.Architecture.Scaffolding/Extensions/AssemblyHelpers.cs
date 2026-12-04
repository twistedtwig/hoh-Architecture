using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Query;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HoH.Architecture.scaffolding.Extensions
{
    internal static class AssemblyHelpers
    {
        internal static void RegisterQueryHandlers(IServiceCollection serviceCollection, ServiceLifetime lifetime, params Assembly[] assemblies)
        {
            Register(serviceCollection, typeof(IQueryHandler<,>), lifetime, assemblies);
        }

        internal static void RegisterCommandHandlers(IServiceCollection serviceCollection, ServiceLifetime lifetime, params Assembly[] assemblies)
        {
            Register(serviceCollection, typeof(ICommandHandler<>), lifetime, assemblies);
        }

        private static void Register(IServiceCollection serviceCollection, Type handlerInterface, ServiceLifetime lifetime, params Assembly[] assemblies)
        {
            if (!Enum.IsDefined(lifetime))
            {
                throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, null);
            }

            var handlerTypes = assemblies
                .Distinct()
                .SelectMany(FindLoadableTypes)
                .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

            foreach (var handlerType in handlerTypes)
            {
                var serviceTypes = handlerType.GetInterfaces()
                    .Where(serviceType => serviceType.IsGenericType && serviceType.GetGenericTypeDefinition() == handlerInterface);

                foreach (var serviceType in serviceTypes)
                {
                    serviceCollection.TryAdd(new ServiceDescriptor(serviceType, handlerType, lifetime));
                }
            }
        }

        private static IEnumerable<Type> FindLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.OfType<Type>();
            }
        }
    }
}

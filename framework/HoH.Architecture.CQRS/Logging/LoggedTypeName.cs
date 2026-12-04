namespace HoH.Architecture.CQRS.Logging
{
    /// <summary>
    /// Produces version independent assembly qualified type names ("Namespace.Type, AssemblyName")
    /// so logged items can be resolved again after the application is redeployed.
    /// </summary>
    public static class LoggedTypeName
    {
        public static string GetName(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);

            var assemblyName = type.Assembly.GetName().Name;
            if (type.IsGenericType && !type.IsGenericTypeDefinition)
            {
                var definition = type.GetGenericTypeDefinition();
                var arguments = string.Join(",", type.GetGenericArguments().Select(argument => $"[{GetName(argument)}]"));
                return $"{definition.FullName}[{arguments}], {assemblyName}";
            }

            return $"{type.FullName ?? type.Name}, {assemblyName}";
        }

        public static Type? Resolve(string typeName)
        {
            if (string.IsNullOrWhiteSpace(typeName))
            {
                return null;
            }

            var type = Type.GetType(typeName, throwOnError: false);
            if (type != null)
            {
                return type;
            }

            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(typeName, throwOnError: false))
                .FirstOrDefault(candidate => candidate != null);
        }
    }
}

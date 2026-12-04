namespace HoH.Architecture.Shared.Configuration
{
    public class HohArchitectureOptions
    {
        public string CommandQueryLoggingConnectionString { get; set; } = "connection string needed";

        public bool EnableSensitiveDataLogging { get; set; }

        public bool? UseServiceCollection { get; set; } = true;

        public bool RunLoggingMigrationsOnStartup { get; set; } = true;

        public static HohArchitectureOptions Default => new HohArchitectureOptions
        {
            UseServiceCollection = true,
            CommandQueryLoggingConnectionString = "connection string needed",
            EnableSensitiveDataLogging = false,
            RunLoggingMigrationsOnStartup = true,
        };
    }
}

using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.Shared.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

Console.WriteLine("Hello, World!");

var services = new ServiceCollection();

services.AddOptions<HohArchitectureOptions>().Configure(options => options.RunLoggingMigrationsOnStartup = false);

services
    .AddDbContext<LoggingDbContext>(builder =>
    {
        builder.UseSqlServer(@"Data Source=localhost;Initial Catalog=frameworkDb; uid=sa;pwd=123456;MultipleActiveResultSets=true; TrustServerCertificate=True;Trusted_Connection=True;");
    });

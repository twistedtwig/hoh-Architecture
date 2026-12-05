# hoh-Architecture

This project is designed to provide a collection of nuget packages to streamline project development using CQRS, EF Core and some DDD principles.

The heart of the workflow is [CQRS](https://martinfowler.com/bliki/CQRS.html). Each action being its own command, the logic is in one place, it is seperate from other logic, so you do not end up with large service classes.

All commands and queries can be automatically logged for future investigations, with sensitive values redacted, the acting user / account captured, and commands replayable from the log.

## Projects

All projects target `net10.0` and use EF Core 10.

| Project | Package | Purpose |
| --- | --- | --- |
| `framework/HoH.Architecture.Shared/HoH.Architecture.Shared.csproj` | HoH-Architecture-Shared | `HohArchitectureOptions` |
| `framework/HoH.Architecture.CQRS/HoH.Architecture.CQRS.csproj` | HoH-Architecture-CQRS | commands, queries, executor, logging, replay, logging migrations |
| `framework/HoH.Architecture.Scaffolding/HoH.Architecture.Scaffolding.csproj` | HoH-Architecture | DI / `IApplicationBuilder` setup (`AddHohArchitecture`, `UseHohArchitecture`). Uses the `Microsoft.AspNetCore.App` shared framework. |
| `framework/HoH.Architecture.Tests` | - | NUnit tests |

The scaffolding project references the CQRS project, which references the Shared project, so an application only needs a reference to `HoH.Architecture.Scaffolding`.

Build and test (from `framework`):

```
dotnet build framework.sln -p:NuGetAudit=false
dotnet test framework.sln -p:NuGetAudit=false
```

### Publishing to nuget.org

`publish-nuget.ps1` (PowerShell 7+, at the repository root) publishes `HoH-Architecture-Shared`, `HoH-Architecture-CQRS` and `HoH-Architecture` together, at the same version, in dependency order:

```powershell
./publish-nuget.ps1 -PackOnly             # test and pack into artifacts/nuget/<version>, no publishing
./publish-nuget.ps1 -Tag                  # publish the <Version> from the project files (2.0.0) and tag the commit v2.0.0
./publish-nuget.ps1 -Version 2.0.1 -Tag   # publish a specific version
```

Without `-Version` it uses the `<Version>` in `HoH.Architecture.Shared.csproj`. Keep the three projects' `<Version>` values the same. Version 2.0.0 is the .NET 10 / EF Core 10 release; nuget.org has 1.0.x versions up to 1.0.100 from the old TeamCity build.

It packs the current **commit** (cloned into a temporary folder), so uncommitted changes are never published. It stops if:
- the commit has not been pushed (override with `-AllowUnpushed`);
- the version already exists on nuget.org;
- the version is not higher than the latest one there.

It runs the tests, packs with symbols (`.snupkg`), asks for confirmation, then pushes. If a push fails part-way, run it again with the same version: packages already on nuget.org are skipped.

**API key:** create one at https://www.nuget.org/account/apikeys with the **Push** scope and the glob pattern `HoH-Architecture*`. The script reads it from `-ApiKey`, else the `NUGET_API_KEY` environment variable, else a hidden prompt, and never stores it.

## Steps to setup an application / Quick start

- add nuget package HOH.Architecture to the application, or add a project reference to `HoH.Architecture.Scaffolding.csproj` (e.g. when using this repository as a git submodule)
- In the setup add
	- `builder.Services.AddHohArchitecture();` (or the logging overload, see [Registering DB logging](#registering-db-logging))
	- `app.UseHohArchitecture();`
	- Setup any configuration overrides, such as getting from config file
- register the query and command handlers with the IServiceCollection
- optionally register an `ICommandQueryContextProvider` so the log records who executed each command / query

```
builder.Services.AddHohArchitecture<EntityFrameworkCommandQueryLogger, LoggingDbContext>(options =>
{
    options.CommandQueryLoggingConnectionString = builder.Configuration.GetConnectionString("Logging")!;
    options.RunLoggingMigrationsOnStartup = true;
});
builder.Services.RegisterQueryHandlers(ServiceLifetime.Scoped, typeof(Program).Assembly);
builder.Services.RegisterCommandHandlers(ServiceLifetime.Scoped, typeof(Program).Assembly);
builder.Services.AddCommandQueryContextProvider<HttpCommandQueryContextProvider>();

var app = builder.Build();
app.UseHohArchitecture();
```

## Configuration
There are various options that can be set at the top level via configuration.  These can be overridden in a variety of ways. The one variable required if the default EF logging is to be used, is to set the connection string.

| Option | Default | Description |
| --- | --- | --- |
| `CommandQueryLoggingConnectionString` | `"connection string needed"` | SQL Server connection string for the logging database |
| `EnableSensitiveDataLogging` | `false` | passed to EF Core `EnableSensitiveDataLogging` for the logging `DbContext` |
| `UseServiceCollection` | `true` | registers `CommandQueryExecutor`, `ServiceProviderQueryCommandLocator` and `CommandReplayer` |
| `RunLoggingMigrationsOnStartup` | `true` | `UseHohArchitecture` applies the logging database migrations |

```
builder.Services.AddHohArchitecture(x =>
{
    x.CommandQueryLoggingConnectionString = "con1";
});
```
Or using appsettings.json
```
builder.Services.Configure<HohArchitectureOptions>(builder.Configuration.GetSection("RootConfig"));
```
Or you could provide [another configuration provider](SampleApi/CustomConfigurationProvider/InMemoryTestCustomConfigurationProvider.cs). These all chain together. [see Program.cs](SampleApi/Program.cs) for examples.

The order in which configuration is applied is:

1) builder.Services.AddHohArchitecture => action parameters (always applied first, whether `AddHohArchitecture` is called before or after the bindings)
2) bindings, such as:
    a) Get section `builder.Services.Configure<HohArchitectureOptions>(builder.Configuration.GetSection("RootConfig"));`
    b) IConfigurationSource `builder.Configuration.Sources.Add(new InMemoryTestCustomConfigurationSource());`

`UseServiceCollection` is read from the action parameters only, as it decides what is registered while the services are being configured.

See SampleAPI => QueryController for an example of executing a query.  It follows this convention
1. use IServiceProvider to get an instance of the IQueryCommandExecutor.
2. Create an instance of the desired query you wish to run
3. call ExecuteQueryAsync on your IQueryCommandExecutor instance.
4. the handler for that query will be called, perform your business logic here.
5. handle result.

## Creating instances of Command and Query Handlers

There are various ways to instantiate an instance:

 1) Manually register with the IServiceProvider:

 `builder.Services.AddScoped<IQueryHandler<TestQuery, TestQueryResult>, TestQueryHandler>();`

Inject the IServiceProvider into the Controller and resolve the handler:

```
public class QueryController : ControllerBase
{
    private readonly IServiceProvider _serviceProvider;
    
    public QueryController(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    [HttpGet]
    [Route("GetTestQuery")]
    public async Task<IQueryResult<TestQueryResult>> GetTestQuery(CancellationToken cancellationToken)
    {
        var query = new TestQuery("This is my message2");
    
        var queryHandler = _serviceProvider.GetRequiredService<IQueryHandler<TestQuery, TestQueryResult>>();
    
        var queryResult = await queryHandler.ExecuteAsync(query, cancellationToken);
    
        return queryResult;
    }
}
```


 2) Resolve with the IServiceProvider:

 `builder.Services.AddScoped<IQueryHandler<TestQuery, TestQueryResult>, TestQueryHandler>();`

Inject the IQueryHandler into the Controller:

```
public class QueryController : ControllerBase
{
    private readonly IQueryHandler<TestQuery, TestQueryResult> _queryHandler;
    
    public QueryController(IQueryHandler<TestQuery, TestQueryResult> queryHandler)
    {
            _queryHandler = queryHandler;
    }

    [HttpGet]
    [Route("GetTestQuery")]
    public async Task<IQueryResult<TestQueryResult>> GetTestQuery(CancellationToken cancellationToken)
    {
        var query = new TestQuery("This is my message2");
        var queryResult = await _queryHandler.ExecuteAsync(query, cancellationToken);
        return queryResult;
    }
}
```

3) Register ServiceProviderQueryCommandLocator, which will intern use IServiceProvider / setting UseServiceCollection option to true will register `ServiceProviderQueryCommandLocator` and `CommandQueryExecutor`

```
builder.Services.AddScoped<IQueryCommandLocator, ServiceProviderQueryCommandLocator>();
builder.Services.AddScoped<IQueryHandler<TestQuery, TestQueryResult>, TestQueryHandler>();
```

Inject the locator and resolve:

```
    public class QueryController : ControllerBase
    {
        private readonly IQueryCommandLocator _locator;

        public QueryController(IQueryCommandLocator locator)
        {
            _locator = locator;
        }

        [HttpGet]
        [Route("GetTestQueryInjected")]
        public async Task<IQueryResult<TestQueryResult>> GetInjectedTestQuery(CancellationToken cancellationToken)
        {
            var query = new TestQuery("This is my message3");

            var queryHandler = await _locator.LocateQueryHandlerAsync<TestQuery, TestQueryResult>();
            var queryResult = await queryHandler.ExecuteAsync(query, cancellationToken);

            return queryResult;
        }
    }
}
```

4) Implement your own IQueryCommandLocator and inject as above. This can allow abstraction on resolving handlers, as well as using a different DI framework. Custom registrations of `IQueryCommandLocator` / `IQueryCommandExecutor` made before calling `AddHohArchitecture` are kept (the defaults are only added if missing).


## Command and Query logging and statistics

If you simply want to resolve and execute a query or command, the above section will cover that. If you want to have a log:

 - What commands and querys have been executed
 - When they executed (UTC)
 - How long it took to run
 - Which handler ran it, whether it succeeded and the exception message if it failed
 - Who executed it (see [Actor / audit context](#actor--audit-context))

 You will need to use the IQueryCommandExecutor, as well as either use `ServiceProviderQueryCommandLocator` or implement your own version of `IQueryCommandLocator`.

 ```
using HoH.Architecture.CQRS.Shared.QueryCommandHandling;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.AspNetCore.Mvc;
using SampleApi.Queries;

namespace SampleApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class QueryController : ControllerBase
    {
        private readonly IQueryCommandExecutor _executor;

        public QueryController(IQueryCommandExecutor executor)
        {
            _executor = executor;
        }

        [HttpGet]
        [Route("GetTestQueryExecutor")]
        public async Task<IQueryResult<TestQueryResult>> GetExecutorTestQuery(CancellationToken cancellationToken)
        {
            var query = new TestQuery("This is my message4");
            return await _executor.ExecuteQueryAsync<TestQuery, TestQueryResult>(query, cancellationToken);
        }
    }
}
 ```

 `CommandQueryExecutor` takes optional `ICommandQueryLogging`, `IExceptionHandler`, `ICommandQueryContextProvider` and `TimeProvider` dependencies. Any that are not registered are skipped (`TimeProvider.System` is used by default), so tests can supply a fake `TimeProvider`.

 ## Command results

 Command handlers return an `ICommandResult`. When the command creates something, return one of the id carrying results:

 - `CommandResultWithIntId` / `ICommandResultWithIntId`
 - `CommandResultWithLongId` / `ICommandResultWithLongId`
 - `CommandResultWithGuidId` / `ICommandResultWithGuidId`

 ```
 return new CommandResultWithGuidId(true, table.Id);
 ```

 ## Using a different DI framework (not IServiceCollection)

 - set AddHohArchitecture => options => UseServiceCollection to false
 - Implement your own IQueryCommandLocator
 - Add CommandQueryExecutor (IQueryCommandExecutor) to your DI.
 - Register Command and Query handlers in your DI.

## Using IServiceCollection

 - set AddHohArchitecture => options => UseServiceCollection to true
 - Register QueryHandlers (example assumes all query handlers are in the same assembly) => builder.Services.RegisterQueryHandlers(ServiceLifetime.Scoped, typeof(ExampleQueryHandler).Assembly);
 - Register CommandHandlers (example assumes all command handlers are in the same assembly) => builder.Services.RegisterCommandHandlers(ServiceLifetime.Scoped, typeof(ExampleQueryHandler).Assembly);

 Only the `IQueryHandler<,>` / `ICommandHandler<>` interfaces of concrete handler classes are registered; abstract and open generic handlers are skipped. Any `ServiceLifetime` can be used.


 ## Registering DB logging 

 - If you do not want to use logging, do not register any `ICommandQueryLogging`
 - Use the `AddHohArchitecture<TLogger, TDbContext>` overload to register `EntityFrameworkCommandQueryLogger` (or your own `ICommandQueryLogging`) together with the SQL Server logging `DbContext`:

 ```
builder.Services.AddHohArchitecture<EntityFrameworkCommandQueryLogger, LoggingDbContext>(x =>
{
    x.CommandQueryLoggingConnectionString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=YourDatabase";
    x.UseServiceCollection = true;
});
 ```

 - Or register your own logger and `DbContext` manually, e.g. `builder.Services.AddScoped<ICommandQueryLogging, YourCommandQueryLogger>()` and `builder.Services.AddDbContext<LoggingDbContext>(options => {})`.

 If you need a different table name for the logging, you can override `LoggingDbContext`.`TableName`

 The log table (`CommandQueryExecutionLogs`) stores:

 | Column | Notes |
 | --- | --- |
 | `Type` | 1 = Query, 2 = Command |
 | `HandlerType` | full name of the handler that ran, empty if no handler could be located |
 | `ItemType` | `"Namespace.Type, AssemblyName"` (version independent) so the item can be resolved again for replay |
 | `ItemJson` | the command / query serialised with [sensitive data](#sensitive-data) redacted |
 | `ExecutionTime` / `TimeSpan` | UTC start time and duration |
 | `Success` / `Error` | outcome and the exception message when one was thrown |
 | `ActorId`, `ActorType`, `AccountId`, `CorrelationId` | nullable, from the [context provider](#actor--audit-context) |

 ## Logging database migrations

 The logging migrations live in `HoH.Architecture.CQRS/Migrations` (SQL Server). By default `app.UseHohArchitecture()` applies any pending migrations to the logging database on startup. If `LoggingDbContext` is not registered nothing happens.

 To manage migrations yourself (e.g. in a deployment pipeline, or when the app does not have DDL rights), turn it off:

 ```
builder.Services.AddHohArchitecture<EntityFrameworkCommandQueryLogger, LoggingDbContext>(options =>
{
    options.CommandQueryLoggingConnectionString = "...";
    options.RunLoggingMigrationsOnStartup = false;
});
 ```

 and apply them with `dotnet ef database update --project framework/HoH.Architecture.CQRS --startup-project framework/Hoh.SetupWebApi --context LoggingDbContext`, `dotnet ef migrations script`, or by calling `serviceProvider.CreateDatabaseRunMigrations<LoggingDbContext>()` yourself.

 `CreateDatabaseRunMigrations<TDb>()` (on `IApplicationBuilder` or `IServiceProvider`) applies migrations when the context has any, otherwise it creates the schema with `EnsureCreated`.

 To add a new logging migration, run `framework/addMigration.bat <Name>` or from `framework/Hoh.SetupWebApi`:

 ```
dotnet ef migrations add <Name> --project ../HoH.Architecture.CQRS/HoH.Architecture.CQRS.csproj --context LoggingDbContext
 ```

 ## Sensitive data

 Commands and queries are serialised to `ItemJson`. Mark any property that must never reach the log (passwords, tokens, card numbers, ...) with `[SensitiveData]` (`HoH.Architecture.CQRS.Logging`). The value is written as `***REDACTED***`, whatever the property type, including `null` values and properties of nested objects.

 ```
public class RegisterUserCommand : ICommand
{
    public string UserName { get; set; } = string.Empty;

    [SensitiveData]
    public string Password { get; set; } = string.Empty;
}

// positional records need the property target
public record LoginCommand(string UserName, [property: SensitiveData] string Password) : ICommand;
 ```

 The redaction is done by `SensitiveDataJsonSerializer`, a `System.Text.Json` type-info modifier. Use `SensitiveDataJsonSerializer.Serialize` / `SensitiveDataJsonSerializer.Options` if you write your own `ICommandQueryLogging` so the same rules apply.

 Note `EnableSensitiveDataLogging` is unrelated: it only controls EF Core's own diagnostic logging for the logging `DbContext`.

 ## Actor / audit context

 To record who executed each command / query, implement `ICommandQueryContextProvider` (`HoH.Architecture.CQRS.Context`) and register it. The executor calls `GetContext()` when execution starts and the logger stores the values in the `ActorId`, `ActorType`, `AccountId` and `CorrelationId` columns. Registering a provider is optional; without one these columns are `null`.

 ```
public class HttpCommandQueryContextProvider : ICommandQueryContextProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCommandQueryContextProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public CommandQueryContext GetContext()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        return new CommandQueryContext
        {
            ActorId = httpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            ActorType = "User",
            AccountId = httpContext?.User.FindFirst("account_id")?.Value,
            CorrelationId = httpContext?.TraceIdentifier,
        };
    }
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddCommandQueryContextProvider<HttpCommandQueryContextProvider>();
 ```

 ## Replaying commands

 Logged commands can be executed again with `ICommandReplayer` (`HoH.Architecture.CQRS.Replay`), registered automatically when `UseServiceCollection` is true (or register `CommandReplayer` yourself). It resolves `ItemType`, deserialises `ItemJson` and runs the command through `IQueryCommandExecutor`, so the replay goes through the normal handler, exception handling and logging (the replay is logged as a new entry).

 ```
var entry = await loggingDbContext.Set<LoggingEntity>().SingleAsync(log => log.Id == id);
var result = await replayer.ReplayAsync(entry, cancellationToken);
 ```

 Limitations:

 - only commands can be replayed (`Type` must be `Command`)
 - **properties marked `[SensitiveData]` were never stored**, so they are replayed with their initial / default value. Commands with sensitive data cannot be replayed faithfully; the handler must cope with the missing value or the command should not be replayed
 - the command type must still exist (same namespace, type and assembly name) and be deserialisable by `System.Text.Json`
 - entries written before `ItemType` became assembly qualified only hold the type's full name; these are resolved by searching the loaded assemblies

 ## Exception handling

 If you want to either know about exceptions or have some control on the flow when one occurs, implement `IExceptionHandler` and register in DI. Allows you to:

  - Log / process the exception then allow the code to continue as before
  - Swallow the exception and return the override provided.

 If the handler returns `null` or sets `AllowExceptionToBubbleUp`, the exception is rethrown. If it is swallowed without a `ResultOverride`, a failed result containing an `ExceptionalMessage` is returned. In all cases the exception message is written to the log's `Error` column.

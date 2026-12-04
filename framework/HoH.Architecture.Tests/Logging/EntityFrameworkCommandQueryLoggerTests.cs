using HoH.Architecture.CQRS.Context;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace HoH.Architecture.Tests.Logging;

public class EntityFrameworkCommandQueryLoggerTests
{
    private LoggingDbContext _dbContext = null!;
    private EntityFrameworkCommandQueryLogger _logger = null!;

    [SetUp]
    public void SetUp()
    {
        _dbContext = InMemoryLoggingDbContextFactory.Create();
        _logger = new EntityFrameworkCommandQueryLogger(_dbContext);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task LogCommandAsync_GivenSensitiveCommand_StoresRedactedJson()
    {
        var command = new RegisterUserCommand { UserName = "alice", Password = "hunter2" };

        await _logger.LogCommandAsync(command, new QueryCommandLoggingResult { Success = true, HandlerType = typeof(RegisterUserCommandHandler) });

        var entity = await _dbContext.Set<LoggingEntity>().SingleAsync();
        entity.ItemJson.ShouldContain("alice");
        entity.ItemJson.ShouldContain(SensitiveDataJsonSerializer.RedactedValue);
        entity.ItemJson.ShouldNotContain("hunter2");
    }

    [Test]
    public async Task LogCommandAsync_GivenResult_StoresHandlerTypeItemTypeAndOutcome()
    {
        var executionTime = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var result = new QueryCommandLoggingResult
        {
            Success = false,
            Error = "boom",
            ExecutionTime = executionTime,
            TimeSpan = TimeSpan.FromSeconds(2),
            HandlerType = typeof(RegisterUserCommandHandler),
        };

        await _logger.LogCommandAsync(new RegisterUserCommand(), result);

        var entity = await _dbContext.Set<LoggingEntity>().SingleAsync();
        entity.Type.ShouldBe(QueryCommandLoggingType.Command);
        entity.HandlerType.ShouldBe(typeof(RegisterUserCommandHandler).FullName);
        entity.ItemType.ShouldBe($"{typeof(RegisterUserCommand).FullName}, {typeof(RegisterUserCommand).Assembly.GetName().Name}");
        Type.GetType(entity.ItemType).ShouldBe(typeof(RegisterUserCommand));
        entity.Success.ShouldBeFalse();
        entity.Error.ShouldBe("boom");
        entity.ExecutionTime.ShouldBe(executionTime);
        entity.TimeSpan.ShouldBe(TimeSpan.FromSeconds(2));
    }

    [Test]
    public async Task LogCommandAsync_GivenNullHandlerTypeAndError_StoresEmptyStrings()
    {
        await _logger.LogCommandAsync(new RegisterUserCommand(), new QueryCommandLoggingResult());

        var entity = await _dbContext.Set<LoggingEntity>().SingleAsync();
        entity.HandlerType.ShouldBe(string.Empty);
        entity.Error.ShouldBe(string.Empty);
    }

    [Test]
    public async Task LogQueryAsync_GivenContext_StoresContextColumns()
    {
        var context = new CommandQueryContext { ActorId = "player-1", ActorType = "Bot", AccountId = "account-9", CorrelationId = "correlation-3" };

        await _logger.LogQueryAsync(new GetUserQuery { UserName = "alice" }, new QueryCommandLoggingResult { Success = true, Context = context });

        var entity = await _dbContext.Set<LoggingEntity>().SingleAsync();
        entity.Type.ShouldBe(QueryCommandLoggingType.Query);
        entity.ActorId.ShouldBe("player-1");
        entity.ActorType.ShouldBe("Bot");
        entity.AccountId.ShouldBe("account-9");
        entity.CorrelationId.ShouldBe("correlation-3");
    }

    [Test]
    public async Task LogQueryAsync_GivenNoContext_StoresNullContextColumns()
    {
        await _logger.LogQueryAsync(new GetUserQuery(), new QueryCommandLoggingResult { Success = true });

        var entity = await _dbContext.Set<LoggingEntity>().SingleAsync();
        entity.ActorId.ShouldBeNull();
        entity.ActorType.ShouldBeNull();
        entity.AccountId.ShouldBeNull();
        entity.CorrelationId.ShouldBeNull();
    }
}

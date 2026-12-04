using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Context;
using HoH.Architecture.CQRS.ExceptionHandling;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.QueryCommandHandling;
using HoH.Architecture.CQRS.Shared.Results;
using HoH.Architecture.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Shouldly;

namespace HoH.Architecture.Tests.Executor;

public class CommandQueryExecutorTests
{
    private static readonly DateTimeOffset StartTime = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private Mock<IQueryCommandLocator> _locator = null!;
    private Mock<ICommandQueryLogging> _logging = null!;
    private FakeTimeProvider _timeProvider = null!;
    private QueryCommandLoggingResult? _loggedCommandResult;
    private QueryCommandLoggingResult? _loggedQueryResult;

    [SetUp]
    public void SetUp()
    {
        _locator = new Mock<IQueryCommandLocator>();
        _logging = new Mock<ICommandQueryLogging>();
        _timeProvider = new FakeTimeProvider(StartTime);
        _loggedCommandResult = null;
        _loggedQueryResult = null;

        _logging
            .Setup(logging => logging.LogCommandAsync(It.IsAny<RegisterUserCommand>(), It.IsAny<QueryCommandLoggingResult>()))
            .Callback<RegisterUserCommand, QueryCommandLoggingResult>((_, result) => _loggedCommandResult = result)
            .Returns(Task.CompletedTask);

        _logging
            .Setup(logging => logging.LogQueryAsync(It.IsAny<GetUserQuery>(), It.IsAny<QueryCommandLoggingResult>()))
            .Callback<GetUserQuery, QueryCommandLoggingResult>((_, result) => _loggedQueryResult = result)
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task ExecuteCommandAsync_GivenHandlerSucceeds_ReturnsResultAndLogsHandlerType()
    {
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>())
            .ReturnsAsync(new RegisterUserCommandHandler());
        var executor = CreateExecutor();

        var result = await executor.ExecuteCommandAsync(new RegisterUserCommand());

        result.Success.ShouldBeTrue();
        _loggedCommandResult.ShouldNotBeNull();
        _loggedCommandResult.HandlerType.ShouldBe(typeof(RegisterUserCommandHandler));
        _loggedCommandResult.Success.ShouldBeTrue();
        _loggedCommandResult.Error.ShouldBeNull();
    }

    [Test]
    public async Task ExecuteCommandAsync_GivenTimeProvider_LogsUtcStartTimeAndElapsedDuration()
    {
        var handler = new Mock<ICommandHandler<RegisterUserCommand>>();
        handler.Setup(commandHandler => commandHandler.ExecuteAsync(It.IsAny<RegisterUserCommand>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                _timeProvider.Advance(TimeSpan.FromMilliseconds(250));
                return Task.FromResult<ICommandResult>(new CommandResult(true));
            });
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>()).ReturnsAsync(handler.Object);
        var executor = CreateExecutor();

        await executor.ExecuteCommandAsync(new RegisterUserCommand());

        _loggedCommandResult.ShouldNotBeNull();
        _loggedCommandResult.ExecutionTime.ShouldBe(StartTime.UtcDateTime);
        _loggedCommandResult.ExecutionTime.Kind.ShouldBe(DateTimeKind.Utc);
        _loggedCommandResult.TimeSpan.ShouldBe(TimeSpan.FromMilliseconds(250));
    }

    [Test]
    public async Task ExecuteCommandAsync_GivenHandlerThrowsAndNoExceptionHandler_RethrowsAndLogsError()
    {
        var handler = CreateThrowingCommandHandler("handler failed");
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>()).ReturnsAsync(handler.Object);
        var executor = CreateExecutor();

        var exception = await Should.ThrowAsync<InvalidOperationException>(() => executor.ExecuteCommandAsync(new RegisterUserCommand()));

        exception.Message.ShouldBe("handler failed");
        _loggedCommandResult.ShouldNotBeNull();
        _loggedCommandResult.Success.ShouldBeFalse();
        _loggedCommandResult.Error.ShouldBe("handler failed");
        _loggedCommandResult.HandlerType.ShouldBe(handler.Object.GetType());
    }

    [Test]
    public async Task ExecuteCommandAsync_GivenLocatorThrows_LogsNullHandlerTypeAndError()
    {
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>())
            .ThrowsAsync(new InvalidOperationException("no handler registered"));
        var executor = CreateExecutor();

        await Should.ThrowAsync<InvalidOperationException>(() => executor.ExecuteCommandAsync(new RegisterUserCommand()));

        _loggedCommandResult.ShouldNotBeNull();
        _loggedCommandResult.HandlerType.ShouldBeNull();
        _loggedCommandResult.Error.ShouldBe("no handler registered");
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ExecuteCommandAsync_GivenExceptionHandlerDoesNotSwallow_Rethrows(bool returnsOutcome)
    {
        var handler = CreateThrowingCommandHandler("handler failed");
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>()).ReturnsAsync(handler.Object);
        var outcome = returnsOutcome ? new ExceptionCommandHandlingOutcome { AllowExceptionToBubbleUp = true } : null;
        var exceptionHandler = new Mock<IExceptionHandler>();
        exceptionHandler.Setup(exceptionHandling => exceptionHandling.HandleCommandExecutionExceptionAsync(It.IsAny<Exception>(), It.IsAny<RegisterUserCommand>()))
            .ReturnsAsync(outcome);
        var executor = CreateExecutor(exceptionHandler.Object);

        await Should.ThrowAsync<InvalidOperationException>(() => executor.ExecuteCommandAsync(new RegisterUserCommand()));

        exceptionHandler.Verify(exceptionHandling => exceptionHandling.HandleCommandExecutionExceptionAsync(It.IsAny<Exception>(), It.IsAny<RegisterUserCommand>()), Times.Once);
        _loggedCommandResult.ShouldNotBeNull();
        _loggedCommandResult.Error.ShouldBe("handler failed");
    }

    [Test]
    public async Task ExecuteCommandAsync_GivenExceptionHandlerWithOverride_ReturnsOverrideAndLogsError()
    {
        var handler = CreateThrowingCommandHandler("handler failed");
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>()).ReturnsAsync(handler.Object);
        var resultOverride = new CommandResult(true, new ExceptionalMessage("recovered"));
        var exceptionHandler = new Mock<IExceptionHandler>();
        exceptionHandler.Setup(exceptionHandling => exceptionHandling.HandleCommandExecutionExceptionAsync(It.IsAny<Exception>(), It.IsAny<RegisterUserCommand>()))
            .ReturnsAsync(new ExceptionCommandHandlingOutcome { ResultOverride = resultOverride });
        var executor = CreateExecutor(exceptionHandler.Object);

        var result = await executor.ExecuteCommandAsync(new RegisterUserCommand());

        result.ShouldBeSameAs(resultOverride);
        _loggedCommandResult.ShouldNotBeNull();
        _loggedCommandResult.Success.ShouldBeTrue();
        _loggedCommandResult.Error.ShouldBe("handler failed");
    }

    [Test]
    public async Task ExecuteCommandAsync_GivenExceptionHandlerWithoutOverride_ReturnsFailedResultWithExceptionMessage()
    {
        var handler = CreateThrowingCommandHandler("handler failed");
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>()).ReturnsAsync(handler.Object);
        var exceptionHandler = new Mock<IExceptionHandler>();
        exceptionHandler.Setup(exceptionHandling => exceptionHandling.HandleCommandExecutionExceptionAsync(It.IsAny<Exception>(), It.IsAny<RegisterUserCommand>()))
            .ReturnsAsync(new ExceptionCommandHandlingOutcome());
        var executor = CreateExecutor(exceptionHandler.Object);

        var result = await executor.ExecuteCommandAsync(new RegisterUserCommand());

        result.Success.ShouldBeFalse();
        var message = result.Messages.ShouldHaveSingleItem().ShouldBeAssignableTo<IExceptionalMessage>();
        message.ShouldNotBeNull();
        message.Errors.ShouldBe(["handler failed"]);
        _loggedCommandResult.ShouldNotBeNull();
        _loggedCommandResult.Success.ShouldBeFalse();
    }

    [Test]
    public async Task ExecuteCommandAsync_GivenContextProvider_PassesContextToLogging()
    {
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>())
            .ReturnsAsync(new RegisterUserCommandHandler());
        var context = new CommandQueryContext { ActorId = "player-1", ActorType = "Human", AccountId = "account-9", CorrelationId = "correlation-3" };
        var contextProvider = new Mock<ICommandQueryContextProvider>();
        contextProvider.Setup(provider => provider.GetContext()).Returns(context);
        var executor = CreateExecutor(contextProvider: contextProvider.Object);

        await executor.ExecuteCommandAsync(new RegisterUserCommand());

        _loggedCommandResult.ShouldNotBeNull();
        _loggedCommandResult.Context.ShouldBe(context);
    }

    [Test]
    public async Task ExecuteCommandAsync_GivenNoContextProvider_LogsNullContext()
    {
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>())
            .ReturnsAsync(new RegisterUserCommandHandler());
        var executor = CreateExecutor();

        await executor.ExecuteCommandAsync(new RegisterUserCommand());

        _loggedCommandResult.ShouldNotBeNull();
        _loggedCommandResult.Context.ShouldBeNull();
    }

    [Test]
    public async Task ExecuteCommandAsync_GivenNoLogging_ReturnsResult()
    {
        _locator.Setup(locator => locator.LocateCommandHandlerAsync<RegisterUserCommand>())
            .ReturnsAsync(new RegisterUserCommandHandler());
        var executor = new CommandQueryExecutor(_locator.Object);

        var result = await executor.ExecuteCommandAsync(new RegisterUserCommand());

        result.Success.ShouldBeTrue();
    }

    [Test]
    public async Task ExecuteQueryAsync_GivenHandlerSucceeds_ReturnsResultAndLogsHandlerTypeAndContext()
    {
        _locator.Setup(locator => locator.LocateQueryHandlerAsync<GetUserQuery, UserDto>())
            .ReturnsAsync(new GetUserQueryHandler());
        var context = new CommandQueryContext { ActorId = "player-1" };
        var contextProvider = new Mock<ICommandQueryContextProvider>();
        contextProvider.Setup(provider => provider.GetContext()).Returns(context);
        var executor = CreateExecutor(contextProvider: contextProvider.Object);

        var result = await executor.ExecuteQueryAsync<GetUserQuery, UserDto>(new GetUserQuery { UserName = "alice" });

        result.Result.UserName.ShouldBe("alice");
        _loggedQueryResult.ShouldNotBeNull();
        _loggedQueryResult.HandlerType.ShouldBe(typeof(GetUserQueryHandler));
        _loggedQueryResult.Success.ShouldBeTrue();
        _loggedQueryResult.Context.ShouldBe(context);
    }

    [Test]
    public async Task ExecuteQueryAsync_GivenHandlerThrowsAndNoExceptionHandler_RethrowsAndLogsError()
    {
        _locator.Setup(locator => locator.LocateQueryHandlerAsync<GetUserQuery, UserDto>())
            .ThrowsAsync(new InvalidOperationException("query failed"));
        var executor = CreateExecutor();

        await Should.ThrowAsync<InvalidOperationException>(() => executor.ExecuteQueryAsync<GetUserQuery, UserDto>(new GetUserQuery()));

        _loggedQueryResult.ShouldNotBeNull();
        _loggedQueryResult.Success.ShouldBeFalse();
        _loggedQueryResult.Error.ShouldBe("query failed");
        _loggedQueryResult.HandlerType.ShouldBeNull();
    }

    [Test]
    public async Task ExecuteQueryAsync_GivenExceptionHandlerWithOverride_ReturnsOverride()
    {
        _locator.Setup(locator => locator.LocateQueryHandlerAsync<GetUserQuery, UserDto>())
            .ThrowsAsync(new InvalidOperationException("query failed"));
        var resultOverride = new QueryResult<UserDto>(false, new UserDto { UserName = "fallback" });
        var exceptionHandler = new Mock<IExceptionHandler>();
        exceptionHandler.Setup(exceptionHandling => exceptionHandling.HandleQueryExecutionExceptionAsync<GetUserQuery, UserDto>(It.IsAny<Exception>(), It.IsAny<GetUserQuery>()))
            .ReturnsAsync(new ExceptionQueryHandlingOutcome<UserDto> { ResultOverride = resultOverride });
        var executor = CreateExecutor(exceptionHandler.Object);

        var result = await executor.ExecuteQueryAsync<GetUserQuery, UserDto>(new GetUserQuery());

        result.ShouldBeSameAs(resultOverride);
        _loggedQueryResult.ShouldNotBeNull();
        _loggedQueryResult.Error.ShouldBe("query failed");
    }

    private CommandQueryExecutor CreateExecutor(IExceptionHandler? exceptionHandler = null, ICommandQueryContextProvider? contextProvider = null)
    {
        return new CommandQueryExecutor(_locator.Object, _logging.Object, exceptionHandler, contextProvider, _timeProvider);
    }

    private static Mock<ICommandHandler<RegisterUserCommand>> CreateThrowingCommandHandler(string message)
    {
        var handler = new Mock<ICommandHandler<RegisterUserCommand>>();
        handler.Setup(commandHandler => commandHandler.ExecuteAsync(It.IsAny<RegisterUserCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(message));
        return handler;
    }
}

using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.CQRS.Replay;
using HoH.Architecture.CQRS.Shared.QueryCommandHandling;
using HoH.Architecture.CQRS.Shared.Results;
using HoH.Architecture.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using Moq;
using Shouldly;

namespace HoH.Architecture.Tests.Replay;

public class CommandReplayerTests
{
    [Test]
    public async Task ReplayAsync_GivenLoggedCommand_ExecutesDeserialisedCommand()
    {
        RegisterUserCommand? replayedCommand = null;
        var expectedResult = new CommandResult(true);
        var executor = new Mock<IQueryCommandExecutor>();
        executor.Setup(commandExecutor => commandExecutor.ExecuteCommandAsync(It.IsAny<RegisterUserCommand>(), It.IsAny<CancellationToken>()))
            .Callback<RegisterUserCommand, CancellationToken>((command, _) => replayedCommand = command)
            .ReturnsAsync(expectedResult);
        var replayer = new CommandReplayer(executor.Object);
        var entity = CreateLoggingEntity(new RegisterUserCommand { UserName = "alice", Password = "hunter2" });

        var result = await replayer.ReplayAsync(entity);

        result.ShouldBeSameAs(expectedResult);
        replayedCommand.ShouldNotBeNull();
        replayedCommand.UserName.ShouldBe("alice");
        replayedCommand.Password.ShouldBe(string.Empty);
    }

    [Test]
    public async Task ReplayAsync_GivenCommandLoggedByExecutor_ReplaysThroughHandler()
    {
        await using var dbContext = InMemoryLoggingDbContextFactory.Create();
        var handler = new Mock<ICommandHandler<RegisterUserCommand>>();
        handler.Setup(commandHandler => commandHandler.ExecuteAsync(It.IsAny<RegisterUserCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommandResult(true));
        var locator = new Mock<IQueryCommandLocator>();
        locator.Setup(commandLocator => commandLocator.LocateCommandHandlerAsync<RegisterUserCommand>()).ReturnsAsync(handler.Object);
        var executor = new CommandQueryExecutor(locator.Object, new EntityFrameworkCommandQueryLogger(dbContext));
        await executor.ExecuteCommandAsync(new RegisterUserCommand { UserName = "bob", Password = "secret" });
        var loggedEntity = await dbContext.Set<LoggingEntity>().SingleAsync();

        var result = await new CommandReplayer(executor).ReplayAsync(loggedEntity);

        result.Success.ShouldBeTrue();
        handler.Verify(commandHandler => commandHandler.ExecuteAsync(
            It.Is<RegisterUserCommand>(command => command.UserName == "bob" && command.Password == string.Empty),
            It.IsAny<CancellationToken>()), Times.Once);
        (await dbContext.Set<LoggingEntity>().CountAsync()).ShouldBe(2);
    }

    [Test]
    public async Task ReplayAsync_GivenQueryLogEntry_ThrowsInvalidOperationException()
    {
        var replayer = new CommandReplayer(Mock.Of<IQueryCommandExecutor>());
        var entity = CreateLoggingEntity(new RegisterUserCommand());
        entity.Type = QueryCommandLoggingType.Query;

        await Should.ThrowAsync<InvalidOperationException>(() => replayer.ReplayAsync(entity));
    }

    [TestCase("Does.Not.Exist, Nowhere")]
    [TestCase("HoH.Architecture.Tests.Fakes.NotACommand, HoH.Architecture.Tests")]
    public async Task ReplayAsync_GivenUnresolvableOrNonCommandType_ThrowsInvalidOperationException(string itemType)
    {
        var replayer = new CommandReplayer(Mock.Of<IQueryCommandExecutor>());
        var entity = new LoggingEntity { Type = QueryCommandLoggingType.Command, ItemType = itemType, ItemJson = "{}" };

        await Should.ThrowAsync<InvalidOperationException>(() => replayer.ReplayAsync(entity));
    }

    private static LoggingEntity CreateLoggingEntity<T>(T command)
    {
        return new LoggingEntity
        {
            Id = 42,
            Type = QueryCommandLoggingType.Command,
            ItemType = LoggedTypeName.GetName(typeof(T)),
            ItemJson = SensitiveDataJsonSerializer.Serialize(command, typeof(T)),
        };
    }
}

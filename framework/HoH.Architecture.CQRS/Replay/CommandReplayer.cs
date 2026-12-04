using System.Reflection;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.CQRS.Shared.QueryCommandHandling;
using HoH.Architecture.CQRS.Shared.Results;

namespace HoH.Architecture.CQRS.Replay
{
    public class CommandReplayer : ICommandReplayer
    {
        private static readonly MethodInfo ExecuteCommandMethod = typeof(IQueryCommandExecutor)
            .GetMethod(nameof(IQueryCommandExecutor.ExecuteCommandAsync))!;

        private readonly IQueryCommandExecutor _executor;

        public CommandReplayer(IQueryCommandExecutor executor)
        {
            _executor = executor;
        }

        public async Task<ICommandResult> ReplayAsync(LoggingEntity loggingEntity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(loggingEntity);

            if (loggingEntity.Type != QueryCommandLoggingType.Command)
            {
                throw new InvalidOperationException($"Log entry {loggingEntity.Id} is a {loggingEntity.Type}; only commands can be replayed.");
            }

            var commandType = LoggedTypeName.Resolve(loggingEntity.ItemType)
                ?? throw new InvalidOperationException($"Unable to resolve command type '{loggingEntity.ItemType}' for log entry {loggingEntity.Id}.");

            if (!typeof(ICommand).IsAssignableFrom(commandType))
            {
                throw new InvalidOperationException($"Type '{commandType.FullName}' for log entry {loggingEntity.Id} is not an {nameof(ICommand)}.");
            }

            if (string.IsNullOrWhiteSpace(loggingEntity.ItemJson))
            {
                throw new InvalidOperationException($"Log entry {loggingEntity.Id} has no serialised command to replay.");
            }

            var command = SensitiveDataJsonSerializer.Deserialize(loggingEntity.ItemJson, commandType)
                ?? throw new InvalidOperationException($"Log entry {loggingEntity.Id} deserialised to null.");

            var execute = ExecuteCommandMethod.MakeGenericMethod(commandType);
            var task = (Task<ICommandResult>)execute.Invoke(_executor, [command, cancellationToken])!;

            return await task;
        }
    }
}

using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Query;

namespace HoH.Architecture.CQRS.Logging
{
    public class EntityFrameworkCommandQueryLogger : ICommandQueryLogging
    {
        private LoggingDbContext DbContext { get; }

        public EntityFrameworkCommandQueryLogger(LoggingDbContext dbContext)
        {
            DbContext = dbContext;
        }

        public async Task LogQueryAsync<T>(T query, QueryCommandLoggingResult result) where T : IQuery
        {
            await LogDataAsync(query, result, QueryCommandLoggingType.Query);
        }

        public async Task LogCommandAsync<T>(T command, QueryCommandLoggingResult result) where T : ICommand
        {
            await LogDataAsync(command, result, QueryCommandLoggingType.Command);
        }

        private async Task LogDataAsync<T>(T item, QueryCommandLoggingResult result, QueryCommandLoggingType type)
        {
            var itemType = item?.GetType() ?? typeof(T);
            var json = string.Empty;
            var error = result.Error ?? string.Empty;
            try
            {
                json = SensitiveDataJsonSerializer.Serialize(item, itemType);
            }
            catch (Exception exception)
            {
                error += $" Unable to serialize item {itemType.Name}, {exception.Message}";
            }

            DbContext.Set<LoggingEntity>().Add(new LoggingEntity
            {
                Type = type,
                ExecutionTime = result.ExecutionTime,
                TimeSpan = result.TimeSpan,
                Success = result.Success,
                Error = error.Trim(),
                ItemJson = json,
                HandlerType = result.HandlerType?.FullName ?? string.Empty,
                ItemType = LoggedTypeName.GetName(itemType),
                ActorId = result.Context?.ActorId,
                ActorType = result.Context?.ActorType,
                AccountId = result.Context?.AccountId,
                CorrelationId = result.Context?.CorrelationId,
            });

            await DbContext.SaveChangesAsync();
        }
    }
}

using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.ExceptionHandling;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;

namespace HoH.Architecture.CQRS.Shared.QueryCommandHandling
{
    public class CommandQueryExecutor : IQueryCommandExecutor
    {
        private readonly IQueryCommandLocator _queryCommandLocator;
        private readonly ICommandQueryLogging? _logging;
        private readonly IExceptionHandler? _exceptionHandler;
        private readonly TimeProvider _timeProvider;

        public CommandQueryExecutor(
            IQueryCommandLocator queryCommandLocator,
            ICommandQueryLogging? logging = null,
            IExceptionHandler? exceptionHandler = null,
            TimeProvider? timeProvider = null)
        {
            _queryCommandLocator = queryCommandLocator;
            _logging = logging;
            _exceptionHandler = exceptionHandler;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public async Task<IQueryResult<TR>> ExecuteQueryAsync<TQ, TR>(TQ query, CancellationToken cancellationToken = default) where TQ : IQuery where TR : class
        {
            var startTime = _timeProvider.GetUtcNow().UtcDateTime;
            var startTimestamp = _timeProvider.GetTimestamp();
            string? error = null;
            Type? queryHandlerType = null;
            IQueryResult<TR>? result = null;

            try
            {
                ArgumentNullException.ThrowIfNull(query);

                var queryHandler = await _queryCommandLocator.LocateQueryHandlerAsync<TQ, TR>();
                if (queryHandler == null)
                {
                    throw new InvalidOperationException($"No query handler found for {typeof(TQ).FullName}.");
                }

                queryHandlerType = queryHandler.GetType();
                result = await queryHandler.ExecuteAsync(query, cancellationToken);
            }
            catch (Exception exception)
            {
                error = exception.Message;

                if (_exceptionHandler == null)
                {
                    throw;
                }

                var outcome = await _exceptionHandler.HandleQueryExecutionExceptionAsync<TQ, TR>(exception, query);
                if (outcome == null || outcome.AllowExceptionToBubbleUp)
                {
                    throw;
                }

                result = outcome.ResultOverride ?? new QueryResult<TR>(false, null!, new ExceptionalMessage(exception));
            }
            finally
            {
                if (_logging != null)
                {
                    var loggingResult = new QueryCommandLoggingResult
                    {
                        Error = error,
                        ExecutionTime = startTime,
                        Success = result?.Success ?? false,
                        TimeSpan = _timeProvider.GetElapsedTime(startTimestamp),
                        HandlerType = queryHandlerType,
                    };

                    await _logging.LogQueryAsync(query, loggingResult);
                }
            }

            return result;
        }

        public async Task<ICommandResult> ExecuteCommandAsync<TC>(TC command, CancellationToken cancellationToken = default) where TC : ICommand
        {
            var startTime = _timeProvider.GetUtcNow().UtcDateTime;
            var startTimestamp = _timeProvider.GetTimestamp();
            string? error = null;
            Type? commandHandlerType = null;
            ICommandResult? result = null;

            try
            {
                ArgumentNullException.ThrowIfNull(command);

                var commandHandler = await _queryCommandLocator.LocateCommandHandlerAsync<TC>();
                if (commandHandler == null)
                {
                    throw new InvalidOperationException($"No command handler found for {typeof(TC).FullName}.");
                }

                commandHandlerType = commandHandler.GetType();
                result = await commandHandler.ExecuteAsync(command, cancellationToken);
            }
            catch (Exception exception)
            {
                error = exception.Message;

                if (_exceptionHandler == null)
                {
                    throw;
                }

                var outcome = await _exceptionHandler.HandleCommandExecutionExceptionAsync<TC>(exception, command);
                if (outcome == null || outcome.AllowExceptionToBubbleUp)
                {
                    throw;
                }

                result = outcome.ResultOverride ?? new CommandResult(false, new ExceptionalMessage(exception));
            }
            finally
            {
                if (_logging != null)
                {
                    var loggingResult = new QueryCommandLoggingResult
                    {
                        Error = error,
                        ExecutionTime = startTime,
                        Success = result?.Success ?? false,
                        TimeSpan = _timeProvider.GetElapsedTime(startTimestamp),
                        HandlerType = commandHandlerType,
                    };

                    await _logging.LogCommandAsync(command, loggingResult);
                }
            }

            return result;
        }
    }
}

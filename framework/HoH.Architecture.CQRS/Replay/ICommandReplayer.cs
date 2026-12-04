using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.CQRS.Shared.Results;

namespace HoH.Architecture.CQRS.Replay
{
    /// <summary>
    /// Re-executes a logged command through <see cref="Shared.QueryCommandHandling.IQueryCommandExecutor"/>.
    /// Members marked with <see cref="SensitiveDataAttribute"/> were redacted when logged, so they are
    /// replayed with their initial / default value; such commands cannot be replayed faithfully.
    /// </summary>
    public interface ICommandReplayer
    {
        Task<ICommandResult> ReplayAsync(LoggingEntity loggingEntity, CancellationToken cancellationToken = default);
    }
}

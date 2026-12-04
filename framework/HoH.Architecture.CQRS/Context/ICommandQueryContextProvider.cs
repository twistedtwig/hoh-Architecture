namespace HoH.Architecture.CQRS.Context
{
    /// <summary>
    /// Optional service that supplies who / what initiated a command or query.
    /// When registered, the executor captures the context and passes it to the logger.
    /// </summary>
    public interface ICommandQueryContextProvider
    {
        CommandQueryContext GetContext();
    }
}

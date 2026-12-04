using HoH.Architecture.CQRS.Context;

namespace HoH.Architecture.CQRS.Logging
{
    public class QueryCommandLoggingResult
    {
        public DateTime ExecutionTime { get; set; }

        public TimeSpan TimeSpan { get; set; }

        public bool Success { get; set; }

        public string? Error { get; set; }

        public Type? HandlerType { get; set; }

        public CommandQueryContext? Context { get; set; }
    }
}

namespace HoH.Architecture.CQRS.Logging
{
    public class LoggingEntity
    {
        public long Id { get; set; }

        public QueryCommandLoggingType Type { get; set; }

        public string HandlerType { get; set; } = string.Empty;

        public string ItemType { get; set; } = string.Empty;

        public DateTime ExecutionTime { get; set; }

        public TimeSpan TimeSpan { get; set; }

        public bool Success { get; set; }

        public string ItemJson { get; set; } = string.Empty;

        public string Error { get; set; } = string.Empty;

        public string? ActorId { get; set; }

        public string? ActorType { get; set; }

        public string? AccountId { get; set; }

        public string? CorrelationId { get; set; }
    }
}

namespace HoH.Architecture.CQRS.Context
{
    public sealed record CommandQueryContext
    {
        public static CommandQueryContext Empty { get; } = new();

        public string? ActorId { get; init; }

        public string? ActorType { get; init; }

        public string? AccountId { get; init; }

        public string? CorrelationId { get; init; }
    }
}

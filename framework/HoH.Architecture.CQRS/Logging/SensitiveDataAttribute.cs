namespace HoH.Architecture.CQRS.Logging
{
    /// <summary>
    /// Marks a property whose value must never be written to the command / query log.
    /// The value is replaced with <see cref="SensitiveDataJsonSerializer.RedactedValue"/> when logged.
    /// For positional records use <c>[property: SensitiveData]</c>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
    public sealed class SensitiveDataAttribute : Attribute
    {
    }
}

using System.Collections.ObjectModel;
using System.Text;

namespace HoH.Architecture.CQRS.Shared.Results;

public class ExceptionalMessage : IExceptionalMessage
{
    public IReadOnlyList<string> Errors { get; }
    public string StackTrace { get; }

    public ExceptionalMessage(params string[] errors)
    {
        Errors = new ReadOnlyCollection<string>(errors ?? Array.Empty<string>());
        StackTrace = string.Empty;
    }

    public ExceptionalMessage(Exception exception, params string[] errors) : this(errors)
    {
        StackTrace = exception?.StackTrace ?? string.Empty;

        if (errors == null || errors.Length == 0)
        {
            Errors = new ReadOnlyCollection<string>(new List<string> { exception?.Message ?? string.Empty });
        }
    }

    public string? Text
    {
        get
        {
            var builder = new StringBuilder();
            foreach (var error in Errors)
            {
                if (!string.IsNullOrWhiteSpace(error))
                {
                    builder.AppendLine(error);
                }
            }

            if (!string.IsNullOrWhiteSpace(StackTrace))
            {
                builder.AppendLine(StackTrace);
            }

            return builder.ToString();
        }
    }
}

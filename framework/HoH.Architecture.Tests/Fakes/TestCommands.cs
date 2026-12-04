using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;

namespace HoH.Architecture.Tests.Fakes;

public class RegisterUserCommand : ICommand
{
    public string UserName { get; set; } = string.Empty;

    [SensitiveData]
    public string Password { get; set; } = string.Empty;

    [SensitiveData]
    public int PinCode { get; set; }

    [SensitiveData]
    public string? SecurityAnswer { get; set; }

    public Address? Address { get; set; }
}

public class Address
{
    public string Street { get; set; } = string.Empty;

    [SensitiveData]
    public string DoorCode { get; set; } = string.Empty;
}

public record LoginCommand(string UserName, [property: SensitiveData] string Password) : ICommand;

public class RegisterUserCommandHandler : ICommandHandler<RegisterUserCommand>
{
    public Task<ICommandResult> ExecuteAsync(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        return Task.FromResult<ICommandResult>(new CommandResult(true));
    }
}

public class GetUserQuery : IQuery
{
    public string UserName { get; set; } = string.Empty;
}

public class UserDto
{
    public string UserName { get; set; } = string.Empty;
}

public class GetUserQueryHandler : IQueryHandler<GetUserQuery, UserDto>, IDisposable
{
    public Task<IQueryResult<UserDto>> ExecuteAsync(GetUserQuery query, CancellationToken cancellationToken)
    {
        return Task.FromResult<IQueryResult<UserDto>>(new QueryResult<UserDto>(true, new UserDto { UserName = query.UserName }));
    }

    public void Dispose()
    {
    }
}

public abstract class AbstractCommandHandler : ICommandHandler<LoginCommand>
{
    public abstract Task<ICommandResult> ExecuteAsync(LoginCommand command, CancellationToken cancellationToken);
}

public class NotACommand
{
    public string Value { get; set; } = string.Empty;
}

using HoH.Architecture.CQRS.Logging;
using Microsoft.EntityFrameworkCore;

namespace HoH.Architecture.Tests.Fakes;

public static class InMemoryLoggingDbContextFactory
{
    public static LoggingDbContext Create()
    {
        var options = new DbContextOptionsBuilder<LoggingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new LoggingDbContext(options);
    }
}

using TaskForge.Application.Common.Abstractions;

namespace TaskForge.Infrastructure.Services;

public sealed class DateTimeService : IDateTime
{
    public DateTime Now => DateTime.Now;

    public DateTime UtcNow => DateTime.UtcNow;
}

namespace TaskForge.Application.Common.Abstractions;

/// <summary>Abstracts the clock so tests and domain logic are deterministic.</summary>
public interface IDateTime
{
    DateTime Now { get; }

    DateTime UtcNow { get; }
}

namespace TaskForge.Application.Projects;

public sealed record ProjectResult(
    int Id,
    string Name,
    string Key,
    int OwnerId,
    string Role,
    DateTime CreatedAt);

public sealed record ProjectSummaryResult(
    int Id,
    string Name,
    string Key,
    int TaskCount,
    string Role,
    DateTime CreatedAt);

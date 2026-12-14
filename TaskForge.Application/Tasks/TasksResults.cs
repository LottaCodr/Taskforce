namespace TaskForge.Application.Tasks;

public sealed record TaskResult(
    int ProjectId,
    int TaskNumber,
    string Key,
    string Title,
    string? Description,
    string Status,
    string Priority,
    int? AssigneeId,
    int ReporterId,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? CompletedAt);

public sealed record TaskSummaryResult(
    int ProjectId,
    int TaskNumber,
    string Key,
    string Title,
    string Status,
    string Priority,
    int? AssigneeId,
    DateTime? DueDate,
    DateTime UpdatedAt);

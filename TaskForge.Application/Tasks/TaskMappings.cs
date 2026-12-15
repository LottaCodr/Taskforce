using TaskForge.Application.Labels;
using TaskForge.Domain.Tasks;

namespace TaskForge.Application.Tasks;

public static class TaskMappings
{
    public static TaskResult ToResult(this TaskItem task, string projectKey) => new(
        task.ProjectId,
        task.TaskNumber,
        $"{projectKey}-{task.TaskNumber}",
        task.Title,
        task.Description,
        task.Status.ToString(),
        task.Priority.ToString(),
        task.AssigneeId,
        task.ReporterId,
        task.DueDate,
        task.CreatedAt,
        task.UpdatedAt,
        task.CompletedAt,
        task.Labels
            .OrderBy(l => l.Name)
            .Select(l => l.ToResult())
            .ToList());

    public static TaskSummaryResult ToSummary(this TaskItem task, string projectKey) => new(
        task.ProjectId,
        task.TaskNumber,
        $"{projectKey}-{task.TaskNumber}",
        task.Title,
        task.Status.ToString(),
        task.Priority.ToString(),
        task.AssigneeId,
        task.DueDate,
        task.UpdatedAt,
        task.Labels
            .OrderBy(l => l.Name)
            .Select(l => l.ToResult())
            .ToList());
}

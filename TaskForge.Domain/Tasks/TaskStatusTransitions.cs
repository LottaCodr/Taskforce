using TaskForge.Domain.Enums;

namespace TaskForge.Domain.Tasks;

/// <summary>
/// The workflow state machine, expressed as data rather than scattered
/// if-statements. Changing the process means changing this table.
/// </summary>
public static class TaskStatusTransitions
{
    private static readonly IReadOnlyDictionary<TaskStatus, TaskStatus[]> Allowed =
        new Dictionary<TaskStatus, TaskStatus[]>
        {
            [TaskStatus.Backlog] = new[] { TaskStatus.Todo, TaskStatus.InProgress },
            [TaskStatus.Todo] = new[] { TaskStatus.InProgress, TaskStatus.Done },
            [TaskStatus.InProgress] = new[] { TaskStatus.InReview, TaskStatus.Todo },
            [TaskStatus.InReview] = new[] { TaskStatus.Done, TaskStatus.InProgress },
            // A finished task may only be reopened back into active work.
            [TaskStatus.Done] = new[] { TaskStatus.InProgress }
        };

    public static bool CanTransition(TaskStatus from, TaskStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    public static IReadOnlyCollection<TaskStatus> AllowedFrom(TaskStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : Array.Empty<TaskStatus>();
}

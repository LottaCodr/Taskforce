using TaskForge.Domain.Enums;

namespace TaskForge.Domain.Tasks.Events;

public sealed class TaskStatusChangedEvent : Common.DomainEvent
{
    public int TaskId { get; }

    public int ProjectId { get; }

    public int TaskNumber { get; }

    public TaskStatus From { get; }

    public TaskStatus To { get; }

    public DateTime ChangedAt { get; }

    public TaskStatusChangedEvent(
        int taskId,
        int projectId,
        int taskNumber,
        TaskStatus from,
        TaskStatus to,
        DateTime changedAt)
    {
        TaskId = taskId;
        ProjectId = projectId;
        TaskNumber = taskNumber;
        From = from;
        To = to;
        ChangedAt = changedAt;
    }
}

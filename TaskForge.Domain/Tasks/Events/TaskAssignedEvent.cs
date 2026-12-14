namespace TaskForge.Domain.Tasks.Events;

public sealed class TaskAssignedEvent : Common.DomainEvent
{
    public int TaskId { get; }

    public int ProjectId { get; }

    public int TaskNumber { get; }

    public int? AssigneeId { get; }

    public int AssignedById { get; }

    public DateTime AssignedAt { get; }

    public TaskAssignedEvent(
        int taskId,
        int projectId,
        int taskNumber,
        int? assigneeId,
        int assignedById,
        DateTime assignedAt)
    {
        TaskId = taskId;
        ProjectId = projectId;
        TaskNumber = taskNumber;
        AssigneeId = assigneeId;
        AssignedById = assignedById;
        AssignedAt = assignedAt;
    }
}

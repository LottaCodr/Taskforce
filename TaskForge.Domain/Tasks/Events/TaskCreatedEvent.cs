namespace TaskForge.Domain.Tasks.Events;

public sealed class TaskCreatedEvent : Common.DomainEvent
{
    public int TaskId { get; }

    public int ProjectId { get; }

    public int TaskNumber { get; }

    public string Title { get; }

    public int ReporterId { get; }

    public TaskCreatedEvent(int taskId, int projectId, int taskNumber, string title, int reporterId)
    {
        TaskId = taskId;
        ProjectId = projectId;
        TaskNumber = taskNumber;
        Title = title;
        ReporterId = reporterId;
    }
}

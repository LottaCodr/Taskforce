using TaskForge.Domain.Common;
using TaskForge.Domain.Enums;
using TaskForge.Domain.Labels;
using TaskForge.Domain.Tasks.Events;

namespace TaskForge.Domain.Tasks;

/// <summary>
/// Aggregate root for a task. All state changes go through explicit methods
/// that validate the workflow rules and raise domain events.
/// </summary>
public class TaskItem : Entity
{
    public int ProjectId { get; private set; }

    /// <summary>Sequential number within the project, rendered as KEY-42.</summary>
    public int TaskNumber { get; private set; }

    public string Title { get; private set; } = default!;

    public string? Description { get; private set; }

    public TaskStatus Status { get; private set; }

    public TaskPriority Priority { get; private set; }

    public int? AssigneeId { get; private set; }

    public int ReporterId { get; private set; }

    public DateTime? DueDate { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    private readonly List<Label> _labels = new();

    public IReadOnlyCollection<Label> Labels => _labels.AsReadOnly();

    private TaskItem()
    {
    }

    public static TaskItem Create(
        int projectId,
        int taskNumber,
        string title,
        string? description,
        TaskPriority priority,
        int reporterId,
        DateTime? dueDate,
        DateTime createdAt)
    {
        var task = new TaskItem
        {
            ProjectId = projectId,
            TaskNumber = taskNumber,
            Title = title,
            Description = description,
            Priority = priority,
            ReporterId = reporterId,
            DueDate = dueDate,
            Status = TaskStatus.Backlog,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };

        task.Raise(new TaskCreatedEvent(task.Id, projectId, taskNumber, title, reporterId));

        return task;
    }

    public void MoveTo(TaskStatus target, DateTime at)
    {
        if (target == Status)
        {
            throw new DomainException($"Task {TaskNumber} is already {target}.");
        }

        if (!TaskStatusTransitions.CanTransition(Status, target))
        {
            throw new DomainException($"Task {TaskNumber} cannot move from {Status} to {target}.");
        }

        var previous = Status;

        Status = target;
        UpdatedAt = at;
        CompletedAt = target == TaskStatus.Done ? at : null;

        Raise(new TaskStatusChangedEvent(Id, ProjectId, TaskNumber, previous, target, at));
    }

    public void AssignTo(int? assigneeId, int assignedById, DateTime at)
    {
        if (AssigneeId == assigneeId)
        {
            return;
        }

        AssigneeId = assigneeId;
        UpdatedAt = at;

        Raise(new TaskAssignedEvent(Id, ProjectId, TaskNumber, assigneeId, assignedById, at));
    }

    public void UpdateDetails(string title, string? description, TaskPriority priority, DateTime? dueDate, DateTime at)
    {
        Title = title;
        Description = description;
        Priority = priority;
        DueDate = dueDate;
        UpdatedAt = at;
    }

    /// <summary>
    /// Replaces the label set. Like <see cref="UpdateDetails"/>, this is a
    /// metadata change and stays silent; the guard against runaway labelling
    /// lives here so no entry point can bypass it.
    /// </summary>
    public void SetLabels(IReadOnlyCollection<Label> labels, DateTime at)
    {
        if (labels.Count > Label.MaxLabelsPerTask)
        {
            throw new DomainException($"A task can have at most {Label.MaxLabelsPerTask} labels.");
        }

        // Identity comparison: EF hands out one instance per row, so an
        // unchanged set can be recognised without depending on generated ids.
        var unchanged = _labels.Count == labels.Count && _labels.All(labels.Contains);

        if (unchanged)
        {
            return;
        }

        _labels.Clear();
        _labels.AddRange(labels);
        UpdatedAt = at;
    }
}

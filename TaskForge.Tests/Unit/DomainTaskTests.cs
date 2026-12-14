using TaskForge.Domain.Common;
using TaskForge.Domain.Enums;
using TaskForge.Domain.Tasks;
using TaskForge.Domain.Tasks.Events;
using Xunit;

namespace TaskForge.Tests.Unit;

public class DomainTaskTests
{
    private static TaskItem CreateTask() =>
        TaskItem.Create(1, 1, "Write tests", null, TaskPriority.Medium, reporterId: 10, dueDate: null, createdAt: new DateTime(2026, 1, 1));

    [Fact]
    public void New_task_starts_in_backlog()
    {
        var task = CreateTask();

        Assert.Equal(TaskStatus.Backlog, task.Status);
        Assert.Null(task.CompletedAt);
        Assert.NotEmpty(task.DomainEvents.OfType<TaskCreatedEvent>());
    }

    [Theory]
    [InlineData(TaskStatus.Backlog, TaskStatus.Todo, true)]
    [InlineData(TaskStatus.Backlog, TaskStatus.InProgress, true)]
    [InlineData(TaskStatus.Backlog, TaskStatus.Done, false)]
    [InlineData(TaskStatus.Todo, TaskStatus.Done, true)]
    [InlineData(TaskStatus.Done, TaskStatus.Todo, false)]
    [InlineData(TaskStatus.Done, TaskStatus.InProgress, true)]
    [InlineData(TaskStatus.InReview, TaskStatus.InProgress, true)]
    public void Workflow_transitions_follow_the_state_machine(TaskStatus from, TaskStatus to, bool allowed)
    {
        Assert.Equal(allowed, TaskStatusTransitions.CanTransition(from, to));
    }

    [Fact]
    public void Move_to_same_status_is_rejected()
    {
        var task = CreateTask();

        var ex = Assert.Throws<DomainException>(() => task.MoveTo(TaskStatus.Backlog, DateTime.UtcNow));

        Assert.Contains("already", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Illegal_transition_is_rejected_and_raises_no_event()
    {
        var task = CreateTask();
        task.ClearDomainEvents();

        Assert.Throws<DomainException>(() => task.MoveTo(TaskStatus.Done, DateTime.UtcNow));

        Assert.Empty(task.DomainEvents);
    }

    [Fact]
    public void Completing_a_task_stamps_CompletedAt_and_raises_status_event()
    {
        var task = CreateTask();
        task.ClearDomainEvents();

        var at = new DateTime(2026, 2, 2, 12, 0, 0, DateTimeKind.Utc);

        task.MoveTo(TaskStatus.Todo, at);
        task.ClearDomainEvents();
        task.MoveTo(TaskStatus.Done, at);

        Assert.Equal(TaskStatus.Done, task.Status);
        Assert.Equal(at, task.CompletedAt);

        var evt = Assert.Single(task.DomainEvents.OfType<TaskStatusChangedEvent>());
        Assert.Equal(TaskStatus.Todo, evt.From);
        Assert.Equal(TaskStatus.Done, evt.To);
    }

    [Fact]
    public void Reopening_a_task_clears_CompletedAt()
    {
        var task = CreateTask();
        var at = new DateTime(2026, 2, 2, 12, 0, 0, DateTimeKind.Utc);

        task.MoveTo(TaskStatus.Todo, at);
        task.MoveTo(TaskStatus.Done, at);
        task.MoveTo(TaskStatus.InProgress, at);

        Assert.Null(task.CompletedAt);
        Assert.Equal(TaskStatus.InProgress, task.Status);
    }

    [Fact]
    public void Assign_raises_an_event_with_the_assigner()
    {
        var task = CreateTask();
        task.ClearDomainEvents();

        task.AssignTo(42, assignedById: 7, at: DateTime.UtcNow);

        var evt = Assert.Single(task.DomainEvents.OfType<TaskAssignedEvent>());
        Assert.Equal(42, evt.AssigneeId);
        Assert.Equal(7, evt.AssignedById);
    }
}

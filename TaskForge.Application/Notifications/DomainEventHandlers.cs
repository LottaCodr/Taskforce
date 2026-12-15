using MediatR;
using Microsoft.Extensions.Logging;
using TaskForge.Domain.Comments.Events;
using TaskForge.Domain.Projects.Events;
using TaskForge.Domain.Tasks.Events;

namespace TaskForge.Application.Notifications;

/// <summary>
/// Example consumers of domain events. These are deliberately lightweight
/// (logging) — in production they would send emails, push to a webhook, or
/// enqueue integration messages. The important property is that they are
/// reached only after the event has been durably stored by the outbox.
/// </summary>
public sealed class TaskStatusChangedEventHandler : INotificationHandler<TaskStatusChangedEvent>
{
    private readonly ILogger<TaskStatusChangedEventHandler> _logger;

    public TaskStatusChangedEventHandler(ILogger<TaskStatusChangedEventHandler> logger) => _logger = logger;

    public Task Handle(TaskStatusChangedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Task {TaskNumber} in project {ProjectId} moved from {From} to {To}",
            notification.TaskNumber,
            notification.ProjectId,
            notification.From,
            notification.To);

        return Task.CompletedTask;
    }
}

public sealed class TaskAssignedEventHandler : INotificationHandler<TaskAssignedEvent>
{
    private readonly ILogger<TaskAssignedEventHandler> _logger;

    public TaskAssignedEventHandler(ILogger<TaskAssignedEventHandler> logger) => _logger = logger;

    public Task Handle(TaskAssignedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Task {TaskNumber} in project {ProjectId} assigned to user {AssigneeId}",
            notification.TaskNumber,
            notification.ProjectId,
            notification.AssigneeId);

        return Task.CompletedTask;
    }
}

public sealed class MemberJoinedProjectEventHandler : INotificationHandler<MemberJoinedProjectEvent>
{
    private readonly ILogger<MemberJoinedProjectEventHandler> _logger;

    public MemberJoinedProjectEventHandler(ILogger<MemberJoinedProjectEventHandler> logger) => _logger = logger;

    public Task Handle(MemberJoinedProjectEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "User {UserId} joined project {ProjectId} as {Role}",
            notification.UserId,
            notification.ProjectId,
            notification.Role);

        return Task.CompletedTask;
    }
}

public sealed class TaskCommentAddedEventHandler : INotificationHandler<TaskCommentAddedEvent>
{
    private readonly ILogger<TaskCommentAddedEventHandler> _logger;

    public TaskCommentAddedEventHandler(ILogger<TaskCommentAddedEventHandler> logger) => _logger = logger;

    public Task Handle(TaskCommentAddedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "User {AuthorId} commented on task {TaskItemId} in project scope",
            notification.AuthorId,
            notification.TaskItemId);

        return Task.CompletedTask;
    }
}

public sealed class TaskCommentDeletedEventHandler : INotificationHandler<TaskCommentDeletedEvent>
{
    private readonly ILogger<TaskCommentDeletedEventHandler> _logger;

    public TaskCommentDeletedEventHandler(ILogger<TaskCommentDeletedEventHandler> logger) => _logger = logger;

    public Task Handle(TaskCommentDeletedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Comment by {AuthorId} on task {TaskItemId} deleted by {DeletedById}",
            notification.AuthorId,
            notification.TaskItemId,
            notification.DeletedById);

        return Task.CompletedTask;
    }
}

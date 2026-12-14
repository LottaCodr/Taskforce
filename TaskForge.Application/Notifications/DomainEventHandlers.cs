using MediatR;
using Microsoft.Extensions.Logging;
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

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;

namespace TaskForge.Application.Tasks.Commands;

public record MoveTaskCommand(int ProjectId, int TaskNumber, TaskStatus TargetStatus)
    : IRequest<Result<TaskResult>>;

public sealed class MoveTaskCommandValidator : AbstractValidator<MoveTaskCommand>
{
    public MoveTaskCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.TaskNumber).GreaterThan(0);
        RuleFor(x => x.TargetStatus).IsInEnum();
    }
}

public sealed class MoveTaskCommandHandler : IRequestHandler<MoveTaskCommand, Result<TaskResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public MoveTaskCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result<TaskResult>> Handle(MoveTaskCommand request, CancellationToken cancellationToken)
    {
        var (project, task) = await LoadTaskAsync(request.ProjectId, request.TaskNumber, cancellationToken);

        var role = project.GetRole(_currentUser.UserId)
            ?? throw new ForbiddenException(ProjectErrors.NotAMember.Message);

        if (!ProjectPermissions.CanWrite(role))
        {
            throw new ForbiddenException(TaskErrors.NoWritePermission.Message);
        }

        // Business rule enforced by the aggregate; the exception is mapped to 422.
        task.MoveTo(request.TargetStatus, _dateTime.UtcNow);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(task.ToResult(project.Key));
    }

    private async Task<(Domain.Projects.Project Project, Domain.Tasks.TaskItem Task)> LoadTaskAsync(
        int projectId,
        int taskNumber,
        CancellationToken cancellationToken)
    {
        var project = await _db.Projects
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken)
            ?? throw new NotFoundException($"Project with id '{projectId}' was not found.");

        var task = await _db.Tasks
            .Include(t => t.Labels)
            .FirstOrDefaultAsync(
            t => t.ProjectId == projectId && t.TaskNumber == taskNumber,
            cancellationToken)
            ?? throw new NotFoundException($"Task '{project.Key}-{taskNumber}' was not found.");

        return (project, task);
    }
}

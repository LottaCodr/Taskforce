using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;

namespace TaskForge.Application.Tasks.Commands;

public record AssignTaskCommand(int ProjectId, int TaskNumber, string? AssigneeEmail)
    : IRequest<Result<TaskResult>>;

public sealed class AssignTaskCommandValidator : AbstractValidator<AssignTaskCommand>
{
    public AssignTaskCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.TaskNumber).GreaterThan(0);
        RuleFor(x => x.AssigneeEmail)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.AssigneeEmail));
    }
}

public sealed class AssignTaskCommandHandler : IRequestHandler<AssignTaskCommand, Result<TaskResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public AssignTaskCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result<TaskResult>> Handle(AssignTaskCommand request, CancellationToken cancellationToken)
    {
        var project = await _db.Projects
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken)
            ?? throw new NotFoundException($"Project with id '{request.ProjectId}' was not found.");

        var role = project.GetRole(_currentUser.UserId)
            ?? throw new ForbiddenException(ProjectErrors.NotAMember.Message);

        if (!ProjectPermissions.CanWrite(role))
        {
            throw new ForbiddenException(TaskErrors.NoWritePermission.Message);
        }

        var task = await _db.Tasks
            .Include(t => t.Labels)
            .FirstOrDefaultAsync(
            t => t.ProjectId == request.ProjectId && t.TaskNumber == request.TaskNumber,
            cancellationToken)
            ?? throw new NotFoundException($"Task '{project.Key}-{request.TaskNumber}' was not found.");

        int? assigneeId = null;

        if (!string.IsNullOrWhiteSpace(request.AssigneeEmail))
        {
            var email = request.AssigneeEmail.Trim().ToLowerInvariant();

            var assignee = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken)
                ?? throw new NotFoundException($"User with email '{request.AssigneeEmail}' was not found.");

            // Assigning to someone outside the project would leak its existence.
            if (!project.IsMember(assignee.Id))
            {
                throw new ForbiddenException("The assignee must be a member of the project.");
            }

            assigneeId = assignee.Id;
        }

        task.AssignTo(assigneeId, _currentUser.UserId, _dateTime.UtcNow);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(task.ToResult(project.Key));
    }
}

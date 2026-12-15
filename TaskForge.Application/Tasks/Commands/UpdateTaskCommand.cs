using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;

namespace TaskForge.Application.Tasks.Commands;

public record UpdateTaskCommand(
    int ProjectId,
    int TaskNumber,
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate) : IRequest<Result<TaskResult>>;

public sealed class UpdateTaskCommandValidator : AbstractValidator<UpdateTaskCommand>
{
    public UpdateTaskCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.TaskNumber).GreaterThan(0);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public sealed class UpdateTaskCommandHandler : IRequestHandler<UpdateTaskCommand, Result<TaskResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public UpdateTaskCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result<TaskResult>> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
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

        task.UpdateDetails(
            request.Title.Trim(),
            string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            request.Priority,
            request.DueDate,
            _dateTime.UtcNow);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(task.ToResult(project.Key));
    }
}

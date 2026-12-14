using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;
using TaskForge.Domain.Tasks;

namespace TaskForge.Application.Tasks.Commands;

public record CreateTaskCommand(
    int ProjectId,
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate) : IRequest<Result<TaskResult>>;

public sealed class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public sealed class CreateTaskCommandHandler : IRequestHandler<CreateTaskCommand, Result<TaskResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public CreateTaskCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result<TaskResult>> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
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

        // Sequential per-project numbering. A unique index on (ProjectId, TaskNumber)
        // makes the database the final arbiter if two requests race.
        var sequence = await _db.Tasks.CountAsync(t => t.ProjectId == project.Id, cancellationToken) + 1;

        var task = TaskItem.Create(
            project.Id,
            sequence,
            request.Title.Trim(),
            string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            request.Priority,
            _currentUser.UserId,
            request.DueDate,
            _dateTime.UtcNow);

        _db.Tasks.Add(task);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(task.ToResult(project.Key));
    }
}

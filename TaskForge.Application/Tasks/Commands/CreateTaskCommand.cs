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

        // Per-project numbering claimed from the project's sequence column.
        // The conditional UPDATE (affected-row count as arbiter) makes the
        // database the final judge: two racing requests cannot claim the same
        // number, and a number is never reused. The unique index on
        // (ProjectId, TaskNumber) remains as a hard backstop.
        var sequence = 0;

        for (var attempt = 0; attempt < 5 && sequence == 0; attempt++)
        {
            var current = await _db.Projects
                .AsNoTracking()
                .Where(p => p.Id == project.Id)
                .Select(p => p.NextTaskNumber)
                .FirstAsync(cancellationToken);

            var claimed = await _db.Projects
                .Where(p => p.Id == project.Id && p.NextTaskNumber == current)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(p => p.NextTaskNumber, current + 1),
                    cancellationToken);

            if (claimed == 1)
            {
                sequence = current;
            }
        }

        if (sequence == 0)
        {
            throw new InvalidOperationException(
                $"Could not claim a task number for project {project.Id} after 5 attempts.");
        }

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

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;
using TaskForge.Application.Tasks;
using TaskForge.Domain.Labels;

namespace TaskForge.Application.Labels.Commands;

public record SetTaskLabelsCommand(
    int ProjectId,
    int TaskNumber,
    IReadOnlyCollection<int> LabelIds) : IRequest<Result<TaskResult>>;

public sealed class SetTaskLabelsCommandValidator : AbstractValidator<SetTaskLabelsCommand>
{
    public SetTaskLabelsCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.TaskNumber).GreaterThan(0);
        RuleFor(x => x.LabelIds).NotNull();
        RuleFor(x => x.LabelIds)
            .Must(ids => ids is null || ids.Count <= Label.MaxLabelsPerTask)
            .WithMessage($"A task can have at most {Label.MaxLabelsPerTask} labels.");
    }
}

public sealed class SetTaskLabelsCommandHandler : IRequestHandler<SetTaskLabelsCommand, Result<TaskResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public SetTaskLabelsCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result<TaskResult>> Handle(SetTaskLabelsCommand request, CancellationToken cancellationToken)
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

        var labelIds = request.LabelIds.Distinct().ToList();

        var labels = await _db.Labels
            .Where(l => l.ProjectId == project.Id && labelIds.Contains(l.Id))
            .ToListAsync(cancellationToken);

        if (labels.Count != labelIds.Count)
        {
            return Result.Failure<TaskResult>(LabelErrors.NotFound);
        }

        task.SetLabels(labels, _dateTime.UtcNow);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(task.ToResult(project.Key));
    }
}

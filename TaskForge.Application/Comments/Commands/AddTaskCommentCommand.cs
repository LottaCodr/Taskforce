using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;
using TaskForge.Domain.Comments;

namespace TaskForge.Application.Comments.Commands;

public record AddTaskCommentCommand(int ProjectId, int TaskNumber, string Body) : IRequest<Result<CommentResult>>;

public sealed class AddTaskCommentCommandValidator : AbstractValidator<AddTaskCommentCommand>
{
    public AddTaskCommentCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.TaskNumber).GreaterThan(0);
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Comment body is required.")
            .MaximumLength(2000);
    }
}

public sealed class AddTaskCommentCommandHandler : IRequestHandler<AddTaskCommentCommand, Result<CommentResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public AddTaskCommentCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result<CommentResult>> Handle(AddTaskCommentCommand request, CancellationToken cancellationToken)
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

        var task = await _db.Tasks.FirstOrDefaultAsync(
            t => t.ProjectId == request.ProjectId && t.TaskNumber == request.TaskNumber,
            cancellationToken)
            ?? throw new NotFoundException($"Task '{project.Key}-{request.TaskNumber}' was not found.");

        var comment = TaskComment.Add(task.Id, _currentUser.UserId, request.Body, _dateTime.UtcNow);

        _db.TaskComments.Add(comment);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(comment.ToResult());
    }
}

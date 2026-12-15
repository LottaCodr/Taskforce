using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;

namespace TaskForge.Application.Comments.Commands;

public record DeleteTaskCommentCommand(int ProjectId, int TaskNumber, int CommentId) : IRequest<Result>;

public sealed class DeleteTaskCommentCommandValidator : AbstractValidator<DeleteTaskCommentCommand>
{
    public DeleteTaskCommentCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.TaskNumber).GreaterThan(0);
        RuleFor(x => x.CommentId).GreaterThan(0);
    }
}

public sealed class DeleteTaskCommentCommandHandler : IRequestHandler<DeleteTaskCommentCommand, Result>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DeleteTaskCommentCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(DeleteTaskCommentCommand request, CancellationToken cancellationToken)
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

        var comment = await _db.TaskComments.FirstOrDefaultAsync(
            c => c.Id == request.CommentId && c.TaskItemId == task.Id,
            cancellationToken)
            ?? throw new NotFoundException(CommentErrors.NotFound.Message);

        // Moderation rule: the author can always delete their own comment, and
        // Owner/Admin can remove any comment in their project.
        if (comment.AuthorId != _currentUser.UserId && !ProjectPermissions.CanManageMembers(role))
        {
            throw new ForbiddenException(CommentErrors.NoDeletePermission.Message);
        }

        comment.MarkDeleted(_currentUser.UserId);
        _db.TaskComments.Remove(comment);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

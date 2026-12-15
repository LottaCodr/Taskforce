using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;

namespace TaskForge.Application.Comments.Commands;

public record UpdateTaskCommentCommand(int ProjectId, int TaskNumber, int CommentId, string Body) : IRequest<Result<CommentResult>>;

public sealed class UpdateTaskCommentCommandValidator : AbstractValidator<UpdateTaskCommentCommand>
{
    public UpdateTaskCommentCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.TaskNumber).GreaterThan(0);
        RuleFor(x => x.CommentId).GreaterThan(0);
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Comment body is required.")
            .MaximumLength(2000);
    }
}

public sealed class UpdateTaskCommentCommandHandler : IRequestHandler<UpdateTaskCommentCommand, Result<CommentResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public UpdateTaskCommentCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result<CommentResult>> Handle(UpdateTaskCommentCommand request, CancellationToken cancellationToken)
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

        if (comment.AuthorId != _currentUser.UserId)
        {
            throw new ForbiddenException(CommentErrors.NotAuthor.Message);
        }

        comment.Edit(request.Body, _dateTime.UtcNow);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(comment.ToResult());
    }
}

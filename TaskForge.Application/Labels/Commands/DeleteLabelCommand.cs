using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;

namespace TaskForge.Application.Labels.Commands;

public record DeleteLabelCommand(int ProjectId, int LabelId) : IRequest<Result>;

public sealed class DeleteLabelCommandValidator : AbstractValidator<DeleteLabelCommand>
{
    public DeleteLabelCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.LabelId).GreaterThan(0);
    }
}

public sealed class DeleteLabelCommandHandler : IRequestHandler<DeleteLabelCommand, Result>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DeleteLabelCommandHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(DeleteLabelCommand request, CancellationToken cancellationToken)
    {
        var project = await _db.Projects
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken)
            ?? throw new NotFoundException($"Project with id '{request.ProjectId}' was not found.");

        var role = project.GetRole(_currentUser.UserId)
            ?? throw new ForbiddenException(ProjectErrors.NotAMember.Message);

        if (!ProjectPermissions.CanManageMembers(role))
        {
            throw new ForbiddenException(LabelErrors.NoManagePermission.Message);
        }

        var label = await _db.Labels.FirstOrDefaultAsync(
            l => l.Id == request.LabelId && l.ProjectId == project.Id,
            cancellationToken)
            ?? throw new NotFoundException($"Label with id '{request.LabelId}' was not found.");

        // Removing the label also detaches it from every task (join rows cascade).
        _db.Labels.Remove(label);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Domain.Enums;

namespace TaskForge.Application.Projects.Commands;

public record AddProjectMemberCommand(int ProjectId, string Email, ProjectRole Role) : IRequest<Result>;

public sealed class AddProjectMemberCommandValidator : AbstractValidator<AddProjectMemberCommand>
{
    public AddProjectMemberCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Role)
            .IsInEnum()
            .NotEqual(ProjectRole.Owner).WithMessage("Ownership is transferred, not granted.");
    }
}

public sealed class AddProjectMemberCommandHandler : IRequestHandler<AddProjectMemberCommand, Result>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public AddProjectMemberCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result> Handle(AddProjectMemberCommand request, CancellationToken cancellationToken)
    {
        var project = await _db.Projects
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken)
            ?? throw new NotFoundException($"Project with id '{request.ProjectId}' was not found.");

        var role = project.GetRole(_currentUser.UserId)
            ?? throw new ForbiddenException("You are not a member of this project.");

        if (!ProjectPermissions.CanManageMembers(role))
        {
            throw new ForbiddenException("Only owners and admins can manage project members.");
        }

        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken)
            ?? throw new NotFoundException($"User with email '{request.Email}' was not found.");

        project.AddMember(user.Id, request.Role, _dateTime.UtcNow);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

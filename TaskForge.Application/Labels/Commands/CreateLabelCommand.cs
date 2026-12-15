using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;
using TaskForge.Domain.Labels;

namespace TaskForge.Application.Labels.Commands;

public record CreateLabelCommand(int ProjectId, string Name, string? Color) : IRequest<Result<LabelResult>>;

public sealed class CreateLabelCommandValidator : AbstractValidator<CreateLabelCommand>
{
    public CreateLabelCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0);
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Label name is required.")
            .MaximumLength(100);
        RuleFor(x => x.Color).MaximumLength(32);
    }
}

public sealed class CreateLabelCommandHandler : IRequestHandler<CreateLabelCommand, Result<LabelResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public CreateLabelCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result<LabelResult>> Handle(CreateLabelCommand request, CancellationToken cancellationToken)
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

        var name = request.Name.Trim();

        var duplicate = await _db.Labels.AnyAsync(
            l => l.ProjectId == project.Id && l.Name == name,
            cancellationToken);

        if (duplicate)
        {
            return Result.Failure<LabelResult>(LabelErrors.DuplicateName);
        }

        var label = Label.Create(project.Id, name, request.Color, _dateTime.UtcNow);

        _db.Labels.Add(label);

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(label.ToResult());
    }
}

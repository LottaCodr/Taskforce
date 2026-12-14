using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Models;
using TaskForge.Domain.Projects;

namespace TaskForge.Application.Projects.Commands;

public record CreateProjectCommand(string Name, string? Key) : IRequest<Result<ProjectResult>>;

public sealed class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Project name is required.")
            .MinimumLength(3).WithMessage("Project name must be at least 3 characters.")
            .MaximumLength(100);

        RuleFor(x => x.Key)
            .MaximumLength(10)
            .Matches("^[A-Za-z0-9]+$").WithMessage("Key may contain letters and digits only.")
            .When(x => !string.IsNullOrWhiteSpace(x.Key));
    }
}

public sealed class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, Result<ProjectResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTime _dateTime;

    public CreateProjectCommandHandler(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTime dateTime)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTime = dateTime;
    }

    public async Task<Result<ProjectResult>> Handle(CreateProjectCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var key = string.IsNullOrWhiteSpace(request.Key)
            ? KeyGenerator.FromName(name)
            : request.Key.Trim().ToUpperInvariant();

        if (await _db.Projects.AnyAsync(p => p.Key == key, cancellationToken))
        {
            return Result.Failure<ProjectResult>(ProjectErrors.DuplicateKey);
        }

        var project = Project.Create(name, key, _currentUser.UserId, _dateTime.UtcNow);

        _db.Projects.Add(project);
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(new ProjectResult(
            project.Id,
            project.Name,
            project.Key,
            project.OwnerId,
            Domain.Enums.ProjectRole.Owner.ToString(),
            project.CreatedAt));
    }
}

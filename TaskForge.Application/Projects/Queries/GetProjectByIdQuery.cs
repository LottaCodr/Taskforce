using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;

namespace TaskForge.Application.Projects.Queries;

public record GetProjectByIdQuery(int ProjectId) : IRequest<Result<ProjectResult>>;

public sealed class GetProjectByIdQueryHandler : IRequestHandler<GetProjectByIdQuery, Result<ProjectResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetProjectByIdQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<ProjectResult>> Handle(GetProjectByIdQuery request, CancellationToken cancellationToken)
    {
        var project = await _db.Projects
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken);

        // Deliberately do not reveal whether the project exists to non-members.
        if (project is null || !project.IsMember(_currentUser.UserId))
        {
            throw new NotFoundException($"Project with id '{request.ProjectId}' was not found.");
        }

        var role = project.GetRole(_currentUser.UserId)!.Value;

        return Result.Success(new ProjectResult(
            project.Id,
            project.Name,
            project.Key,
            project.OwnerId,
            role.ToString(),
            project.CreatedAt));
    }
}

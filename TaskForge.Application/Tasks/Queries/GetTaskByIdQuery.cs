using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;

namespace TaskForge.Application.Tasks.Queries;

public record GetTaskByIdQuery(int ProjectId, int TaskNumber) : IRequest<Result<TaskResult>>;

public sealed class GetTaskByIdQueryHandler : IRequestHandler<GetTaskByIdQuery, Result<TaskResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetTaskByIdQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<TaskResult>> Handle(GetTaskByIdQuery request, CancellationToken cancellationToken)
    {
        var project = await _db.Projects
            .AsNoTracking()
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken);

        if (project is null || !project.IsMember(_currentUser.UserId))
        {
            throw new NotFoundException($"Task in project '{request.ProjectId}' was not found.");
        }

        var task = await _db.Tasks
            .AsNoTracking()
            .Include(t => t.Labels)
            .FirstOrDefaultAsync(
                t => t.ProjectId == request.ProjectId && t.TaskNumber == request.TaskNumber,
                cancellationToken)
            ?? throw new NotFoundException($"Task '{project.Key}-{request.TaskNumber}' was not found.");

        return Result.Success(task.ToResult(project.Key));
    }
}

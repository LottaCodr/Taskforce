using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;

namespace TaskForge.Application.Labels.Queries;

public record GetLabelsQuery(int ProjectId) : IRequest<Result<List<LabelResult>>>;

public sealed class GetLabelsQueryHandler : IRequestHandler<GetLabelsQuery, Result<List<LabelResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetLabelsQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<List<LabelResult>>> Handle(GetLabelsQuery request, CancellationToken cancellationToken)
    {
        var project = await _db.Projects
            .AsNoTracking()
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken);

        if (project is null || !project.IsMember(_currentUser.UserId))
        {
            throw new NotFoundException($"Project with id '{request.ProjectId}' was not found.");
        }

        var labels = await _db.Labels
            .AsNoTracking()
            .Where(l => l.ProjectId == project.Id)
            .OrderBy(l => l.Name)
            .Select(l => new LabelResult(l.Id, l.Name, l.Color))
            .ToListAsync(cancellationToken);

        return Result.Success(labels);
    }
}

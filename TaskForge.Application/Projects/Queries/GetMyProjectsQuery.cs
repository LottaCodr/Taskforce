using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Models;

namespace TaskForge.Application.Projects.Queries;

public record GetMyProjectsQuery(int Page = 1, int PageSize = 20)
    : IRequest<Result<PagedList<ProjectSummaryResult>>>;

public sealed class GetMyProjectsQueryHandler
    : IRequestHandler<GetMyProjectsQuery, Result<PagedList<ProjectSummaryResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetMyProjectsQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<ProjectSummaryResult>>> Handle(
        GetMyProjectsQuery request,
        CancellationToken cancellationToken)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize;

        // Project to a translatable shape, page at the database, then map to the
        // public DTO in memory (enum formatting is not EF-translatable).
        var query = _db.Projects
            .AsNoTracking()
            .Where(p => p.Members.Any(m => m.UserId == _currentUser.UserId))
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Key,
                p.CreatedAt,
                TaskCount = _db.Tasks.Count(t => t.ProjectId == p.Id),
                Role = p.Members
                    .Where(m => m.UserId == _currentUser.UserId)
                    .Select(m => m.Role)
                    .FirstOrDefault()
            });

        var paged = await PagedList.CreateAsync(query, page, pageSize, cancellationToken);

        var items = paged.Items
            .Select(x => new ProjectSummaryResult(
                x.Id,
                x.Name,
                x.Key,
                x.TaskCount,
                x.Role.ToString(),
                x.CreatedAt))
            .ToList();

        var result = new PagedList<ProjectSummaryResult>(
            items,
            paged.TotalCount,
            paged.Page,
            paged.PageSize);

        return Result.Success(result);
    }
}

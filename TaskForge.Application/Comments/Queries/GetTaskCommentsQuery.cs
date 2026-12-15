using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;

namespace TaskForge.Application.Comments.Queries;

public record GetTaskCommentsQuery(
    int ProjectId,
    int TaskNumber,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedList<CommentResult>>>;

public sealed class GetTaskCommentsQueryHandler
    : IRequestHandler<GetTaskCommentsQuery, Result<PagedList<CommentResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetTaskCommentsQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<CommentResult>>> Handle(
        GetTaskCommentsQuery request,
        CancellationToken cancellationToken)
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
            .FirstOrDefaultAsync(
                t => t.ProjectId == request.ProjectId && t.TaskNumber == request.TaskNumber,
                cancellationToken)
            ?? throw new NotFoundException($"Task '{project.Key}-{request.TaskNumber}' was not found.");

        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize;

        // Chronological thread order, database-side paging.
        var query = _db.TaskComments
            .AsNoTracking()
            .Where(c => c.TaskItemId == task.Id)
            .OrderBy(c => c.Id)
            .Select(c => new { c.Id, c.TaskItemId, c.AuthorId, c.Body, c.CreatedAt, c.ModifiedAt });

        var paged = await PagedList.CreateAsync(query, page, pageSize, cancellationToken);

        var items = paged.Items
            .Select(x => new CommentResult(x.Id, x.TaskItemId, x.AuthorId, x.Body, x.CreatedAt, x.ModifiedAt))
            .ToList();

        var result = new PagedList<CommentResult>(
            items,
            paged.TotalCount,
            paged.Page,
            paged.PageSize);

        return Result.Success(result);
    }
}

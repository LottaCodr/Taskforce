using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Exceptions;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Labels;

namespace TaskForge.Application.Tasks.Queries;

public record GetProjectTasksQuery(
    int ProjectId,
    TaskStatus? Status,
    int? AssigneeId,
    string? Search = null,
    int? LabelId = null,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedList<TaskSummaryResult>>>;

public sealed class GetProjectTasksQueryHandler
    : IRequestHandler<GetProjectTasksQuery, Result<PagedList<TaskSummaryResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetProjectTasksQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedList<TaskSummaryResult>>> Handle(
        GetProjectTasksQuery request,
        CancellationToken cancellationToken)
    {
        var project = await _db.Projects
            .AsNoTracking()
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken);

        if (project is null || !project.IsMember(_currentUser.UserId))
        {
            throw new NotFoundException($"Project with id '{request.ProjectId}' was not found.");
        }

        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize;
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();

        // Translatable projection, database-side paging, DTO mapping in memory.
        var query = _db.Tasks
            .AsNoTracking()
            .Where(t => t.ProjectId == project.Id)
            .Where(t => request.Status == null || t.Status == request.Status)
            .Where(t => request.AssigneeId == null || t.AssigneeId == request.AssigneeId)
            .Where(t => search == null
                || t.Title.Contains(search)
                || (t.Description != null && t.Description.Contains(search)))
            .Where(t => request.LabelId == null || t.Labels.Any(l => l.Id == request.LabelId))
            .OrderByDescending(t => t.TaskNumber)
            .Select(t => new
            {
                t.Id,
                t.ProjectId,
                t.TaskNumber,
                t.Title,
                t.Status,
                t.Priority,
                t.AssigneeId,
                t.DueDate,
                t.UpdatedAt
            });

        var paged = await PagedList.CreateAsync(query, page, pageSize, cancellationToken);

        // One batched query fetches labels for the whole page — no N+1.
        var taskIds = paged.Items.Select(x => x.Id).ToList();

        var labelRows = await _db.Tasks
            .AsNoTracking()
            .Where(t => taskIds.Contains(t.Id))
            .SelectMany(t => t.Labels.Select(l => new { TaskId = t.Id, l.Id, l.Name, l.Color }))
            .ToListAsync(cancellationToken);

        var labelsByTask = labelRows
            .GroupBy(x => x.TaskId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(x => x.Name).Select(x => new LabelResult(x.Id, x.Name, x.Color)).ToList());

        var items = paged.Items
            .Select(x => new TaskSummaryResult(
                x.ProjectId,
                x.TaskNumber,
                $"{project.Key}-{x.TaskNumber}",
                x.Title,
                x.Status.ToString(),
                x.Priority.ToString(),
                x.AssigneeId,
                x.DueDate,
                x.UpdatedAt,
                labelsByTask.TryGetValue(x.Id, out var labels) ? labels : new List<LabelResult>()))
            .ToList();

        var result = new PagedList<TaskSummaryResult>(
            items,
            paged.TotalCount,
            paged.Page,
            paged.PageSize);

        return Result.Success(result);
    }
}

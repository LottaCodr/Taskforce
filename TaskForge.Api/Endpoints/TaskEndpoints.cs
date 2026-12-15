using MediatR;
using TaskForge.Api.Contracts;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Labels;
using TaskForge.Application.Labels.Commands;
using TaskForge.Application.Tasks;
using TaskForge.Application.Tasks.Commands;
using TaskForge.Application.Tasks.Queries;

namespace TaskForge.Api.Endpoints;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects/{projectId:int}/tasks")
            .WithTags("Tasks")
            .RequireAuthorization();

        group.MapPost(
            "/",
            async (int projectId, CreateTaskRequest request, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new CreateTaskCommand(projectId, request.Title, request.Description, request.Priority, request.DueDate),
                    cancellationToken);

                return result.IsSuccess
                    ? Results.Created($"/api/projects/{projectId}/tasks/{result.Value.TaskNumber}", result.Value)
                    : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Message });
            })
            .WithName("CreateTask")
            .WithSummary("Create a task in a project. Requires a writing role.")
            .Produces<TaskResult>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet(
            "/",
            async (
                int projectId,
                ISender mediator,
                TaskStatus? status,
                int? assigneeId,
                string? search,
                int? labelId,
                int? page,
                int? pageSize,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new GetProjectTasksQuery(projectId, status, assigneeId, search, labelId, page ?? 1, pageSize ?? 20),
                    cancellationToken);

                return result.ToOk();
            })
            .WithName("GetProjectTasks")
            .WithSummary("List a project's tasks, optionally filtered by status, assignee, text search and label.")
            .Produces<PagedList<TaskSummaryResult>>(StatusCodes.Status200OK);

        group.MapGet(
            "/{taskNumber:int}",
            async (int projectId, int taskNumber, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new GetTaskByIdQuery(projectId, taskNumber), cancellationToken);

                return result.ToOk();
            })
            .WithName("GetTask")
            .WithSummary("Get a single task by its project-local number.")
            .Produces<TaskResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch(
            "/{taskNumber:int}/status",
            async (
                int projectId,
                int taskNumber,
                MoveTaskRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new MoveTaskCommand(projectId, taskNumber, request.TargetStatus),
                    cancellationToken);

                return result.ToOk();
            })
            .WithName("MoveTask")
            .WithSummary("Move a task to a new status, subject to the workflow rules.")
            .Produces<TaskResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPatch(
            "/{taskNumber:int}/assignee",
            async (
                int projectId,
                int taskNumber,
                AssignTaskRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new AssignTaskCommand(projectId, taskNumber, request.AssigneeEmail),
                    cancellationToken);

                return result.ToOk();
            })
            .WithName("AssignTask")
            .WithSummary("Assign a task to a project member, or unassign with a null email.")
            .Produces<TaskResult>(StatusCodes.Status200OK);

        group.MapPut(
            "/{taskNumber:int}",
            async (
                int projectId,
                int taskNumber,
                UpdateTaskRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new UpdateTaskCommand(
                        projectId,
                        taskNumber,
                        request.Title,
                        request.Description,
                        request.Priority,
                        request.DueDate),
                    cancellationToken);

                return result.ToOk();
            })
            .WithName("UpdateTask")
            .WithSummary("Update a task's title, description, priority and due date.")
            .Produces<TaskResult>(StatusCodes.Status200OK);

        group.MapPut(
            "/{taskNumber:int}/labels",
            async (
                int projectId,
                int taskNumber,
                SetTaskLabelsRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new SetTaskLabelsCommand(projectId, taskNumber, request.LabelIds),
                    cancellationToken);

                return result.ToOk();
            })
            .WithName("SetTaskLabels")
            .WithSummary("Replace a task's label set. All labels must belong to the project.")
            .Produces<TaskResult>(StatusCodes.Status200OK);

        return app;
    }
}

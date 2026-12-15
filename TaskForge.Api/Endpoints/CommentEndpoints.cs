using MediatR;
using TaskForge.Api.Contracts;
using TaskForge.Application.Comments;
using TaskForge.Application.Comments.Commands;
using TaskForge.Application.Comments.Queries;
using TaskForge.Application.Common.Models;

namespace TaskForge.Api.Endpoints;

public static class CommentEndpoints
{
    public static IEndpointRouteBuilder MapCommentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects/{projectId:int}/tasks/{taskNumber:int}/comments")
            .WithTags("Comments")
            .RequireAuthorization();

        group.MapPost(
            "/",
            async (
                int projectId,
                int taskNumber,
                AddCommentRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new AddTaskCommentCommand(projectId, taskNumber, request.Body),
                    cancellationToken);

                return result.IsSuccess
                    ? Results.Created($"/api/projects/{projectId}/tasks/{taskNumber}/comments/{result.Value.Id}", result.Value)
                    : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Message });
            })
            .WithName("AddTaskComment")
            .WithSummary("Comment on a task. Requires a writing role.")
            .Produces<CommentResult>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet(
            "/",
            async (
                int projectId,
                int taskNumber,
                ISender mediator,
                int? page,
                int? pageSize,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new GetTaskCommentsQuery(projectId, taskNumber, page ?? 1, pageSize ?? 20),
                    cancellationToken);

                return result.ToOk();
            })
            .WithName("GetTaskComments")
            .WithSummary("List a task's comments in chronological order.")
            .Produces<PagedList<CommentResult>>(StatusCodes.Status200OK);

        group.MapPut(
            "/{commentId:int}",
            async (
                int projectId,
                int taskNumber,
                int commentId,
                UpdateCommentRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new UpdateTaskCommentCommand(projectId, taskNumber, commentId, request.Body),
                    cancellationToken);

                return result.ToOk();
            })
            .WithName("UpdateTaskComment")
            .WithSummary("Edit a comment. Only the comment author may edit it.")
            .Produces<CommentResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete(
            "/{commentId:int}",
            async (
                int projectId,
                int taskNumber,
                int commentId,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new DeleteTaskCommentCommand(projectId, taskNumber, commentId),
                    cancellationToken);

                return result.ToNoContent();
            })
            .WithName("DeleteTaskComment")
            .WithSummary("Delete a comment. The author or a project Owner/Admin may delete it.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}

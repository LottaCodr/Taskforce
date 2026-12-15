using MediatR;
using TaskForge.Api.Contracts;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Labels;
using TaskForge.Application.Labels.Commands;
using TaskForge.Application.Labels.Queries;

namespace TaskForge.Api.Endpoints;

public static class LabelEndpoints
{
    public static IEndpointRouteBuilder MapLabelEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects/{projectId:int}/labels")
            .WithTags("Labels")
            .RequireAuthorization();

        group.MapPost(
            "/",
            async (
                int projectId,
                CreateLabelRequest request,
                ISender mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new CreateLabelCommand(projectId, request.Name, request.Color),
                    cancellationToken);

                return result.IsSuccess
                    ? Results.Created($"/api/projects/{projectId}/labels/{result.Value.Id}", result.Value)
                    : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Message });
            })
            .WithName("CreateLabel")
            .WithSummary("Create a project label. Owner/Admin only.")
            .Produces<LabelResult>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet(
            "/",
            async (int projectId, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new GetLabelsQuery(projectId), cancellationToken);

                return result.ToOk();
            })
            .WithName("GetLabels")
            .WithSummary("List a project's labels.")
            .Produces<List<LabelResult>>(StatusCodes.Status200OK);

        group.MapDelete(
            "/{labelId:int}",
            async (int projectId, int labelId, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new DeleteLabelCommand(projectId, labelId), cancellationToken);

                return result.ToNoContent();
            })
            .WithName("DeleteLabel")
            .WithSummary("Delete a label and detach it from every task. Owner/Admin only.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}

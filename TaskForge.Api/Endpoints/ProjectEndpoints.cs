using MediatR;
using TaskForge.Api.Contracts;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;
using TaskForge.Application.Projects.Commands;
using TaskForge.Application.Projects.Queries;

namespace TaskForge.Api.Endpoints;

public static class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/projects").WithTags("Projects").RequireAuthorization();

        group.MapPost(
            "/",
            async (CreateProjectRequest request, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new CreateProjectCommand(request.Name, request.Key),
                    cancellationToken);

                return result.IsSuccess
                    ? Results.Created($"/api/projects/{result.Value.Id}", result.Value)
                    : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Message });
            })
            .WithName("CreateProject")
            .WithSummary("Create a project. The key is derived from the name when omitted.")
            .Produces<ProjectResult>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapGet(
            "/",
            async (ISender mediator, int? page, int? pageSize, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new GetMyProjectsQuery(page ?? 1, pageSize ?? 20),
                    cancellationToken);

                return result.ToOk();
            })
            .WithName("GetMyProjects")
            .WithSummary("List projects the authenticated user belongs to (paged).")
            .Produces<PagedList<ProjectSummaryResult>>(StatusCodes.Status200OK);

        group.MapGet(
            "/{projectId:int}",
            async (int projectId, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new GetProjectByIdQuery(projectId), cancellationToken);

                return result.ToOk();
            })
            .WithName("GetProject")
            .WithSummary("Get a project by id. Only members can read it.")
            .Produces<ProjectResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost(
            "/{projectId:int}/members",
            async (int projectId, AddProjectMemberRequest request, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new AddProjectMemberCommand(projectId, request.Email, request.Role),
                    cancellationToken);

                return result.ToNoContent();
            })
            .WithName("AddProjectMember")
            .WithSummary("Add a member by email. Requires Owner or Admin.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete(
            "/{projectId:int}/members",
            async (int projectId, string email, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new RemoveProjectMemberCommand(projectId, email),
                    cancellationToken);

                return result.ToNoContent();
            })
            .WithName("RemoveProjectMember")
            .WithSummary("Remove a member by email. Requires Owner or Admin.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}

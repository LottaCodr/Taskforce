using MediatR;
using TaskForge.Api.Contracts;
using TaskForge.Application.Users.Queries;

namespace TaskForge.Api.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users").WithTags("Users").RequireAuthorization();

        group.MapGet(
            "/me",
            async (ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(new GetMeQuery(), cancellationToken);

                return result.ToOk();
            })
            .WithName("GetCurrentUser")
            .WithSummary("Get the profile of the authenticated user.")
            .Produces<MeResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }
}

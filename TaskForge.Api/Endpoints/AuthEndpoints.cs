using MediatR;
using TaskForge.Api.Contracts;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Users;
using TaskForge.Application.Users.Commands;

namespace TaskForge.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // The auth endpoints carry a per-IP rate limit: brute-force attempts
        // against login/register/refresh get 429 long before they get lucky.
        var group = app.MapGroup("/api/auth")
            .WithTags("Auth")
            .RequireRateLimiting("auth");

        group.MapPost(
            "/register",
            async (RegisterUserRequest request, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new RegisterUserCommand(request.Email, request.DisplayName, request.Password),
                    cancellationToken);

                return result.IsSuccess
                    ? Results.Created($"/api/users/{result.Value.UserId}", result.Value)
                    : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Message });
            })
            .AllowAnonymous()
            .WithName("RegisterUser")
            .WithSummary("Register a new account and receive a JWT access token.")
            .Produces<AuthResult>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost(
            "/login",
            async (LoginUserRequest request, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new LoginUserCommand(request.Email, request.Password),
                    cancellationToken);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Message });
            })
            .AllowAnonymous()
            .WithName("LoginUser")
            .WithSummary("Authenticate with email and password; returns a JWT access token.")
            .Produces<AuthResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost(
            "/refresh",
            async (RefreshRequest request, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new RefreshTokenCommand(request.RefreshToken),
                    cancellationToken);

                return result.ToOk();
            })
            .AllowAnonymous()
            .WithName("RefreshToken")
            .WithSummary("Exchange a refresh token for a new access + refresh pair (rotation).")
            .Produces<AuthResult>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost(
            "/logout",
            async (LogoutRequest request, ISender mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new RevokeRefreshTokenCommand(request.RefreshToken),
                    cancellationToken);

                return result.ToNoContent();
            })
            .AllowAnonymous()
            .WithName("Logout")
            .WithSummary("Revoke a refresh token. Idempotent: unknown tokens also return 204.")
            .Produces(StatusCodes.Status204NoContent);

        return app;
    }
}

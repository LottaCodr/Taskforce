using MediatR;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Models;

namespace TaskForge.Application.Users.Queries;

public sealed record MeResult(int UserId, string Email, string DisplayName);

public record GetMeQuery : IRequest<Result<MeResult>>;

public sealed class GetMeQueryHandler : IRequestHandler<GetMeQuery, Result<MeResult>>
{
    private readonly ICurrentUserService _currentUser;

    public GetMeQueryHandler(ICurrentUserService currentUser) => _currentUser = currentUser;

    public Task<Result<MeResult>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        var result = new MeResult(_currentUser.UserId, _currentUser.Email, _currentUser.DisplayName);

        return Task.FromResult(Result.Success(result));
    }
}

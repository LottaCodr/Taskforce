using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Models;
using TaskForge.Domain.Users;

namespace TaskForge.Application.Users.Commands;

public record RevokeRefreshTokenCommand(string RefreshToken) : IRequest<Result>;

public sealed class RevokeRefreshTokenCommandValidator : AbstractValidator<RevokeRefreshTokenCommand>
{
    public RevokeRefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
    }
}

public sealed class RevokeRefreshTokenCommandHandler : IRequestHandler<RevokeRefreshTokenCommand, Result>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTime _dateTime;

    public RevokeRefreshTokenCommandHandler(IApplicationDbContext db, IDateTime dateTime)
    {
        _db = db;
        _dateTime = dateTime;
    }

    public async Task<Result> Handle(RevokeRefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var hash = RefreshToken.Hash(request.RefreshToken);

        var stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        // Idempotent logout: revoking an unknown or already-revoked token is a
        // no-op success - the caller's goal (it cannot be used) already holds.
        if (stored is not null && stored.RevokedAt is null)
        {
            stored.Revoke(_dateTime.UtcNow);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}

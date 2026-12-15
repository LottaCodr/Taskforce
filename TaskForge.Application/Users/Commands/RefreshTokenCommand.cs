using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Models;
using TaskForge.Domain.Users;

namespace TaskForge.Application.Users.Commands;

public record RefreshTokenCommand(string RefreshToken) : IRequest<Result<AuthResult>>;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
    }
}

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<AuthResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ITokenService _tokenService;
    private readonly IDateTime _dateTime;

    public RefreshTokenCommandHandler(
        IApplicationDbContext db,
        ITokenService tokenService,
        IDateTime dateTime)
    {
        _db = db;
        _tokenService = tokenService;
        _dateTime = dateTime;
    }

    public async Task<Result<AuthResult>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var now = _dateTime.UtcNow;
        var hash = RefreshToken.Hash(request.RefreshToken);

        var stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null)
        {
            return Result.Failure<AuthResult>(AuthErrors.InvalidRefreshToken);
        }

        // Presenting a rotated token is a theft signal: kill the successor
        // chain (one hop) and make the caller sign in again. A token revoked
        // without rotation (logout) is a plain rejection.
        if (stored.RevokedAt is not null)
        {
            if (stored.ReplacedByHash is not null)
            {
                var successor = await _db.RefreshTokens
                    .FirstOrDefaultAsync(t => t.TokenHash == stored.ReplacedByHash, cancellationToken);

                if (successor is not null && successor.RevokedAt is null)
                {
                    successor.Revoke(now);
                    await _db.SaveChangesAsync(cancellationToken);
                }

                return Result.Failure<AuthResult>(AuthErrors.RefreshTokenReuse);
            }

            return Result.Failure<AuthResult>(AuthErrors.InvalidRefreshToken);
        }

        if (now >= stored.ExpiresAt)
        {
            stored.Revoke(now);
            await _db.SaveChangesAsync(cancellationToken);

            return Result.Failure<AuthResult>(AuthErrors.InvalidRefreshToken);
        }

        // Rotation: the presented token dies here; its successor carries on.
        var nextToken = _tokenService.GenerateRefreshToken();
        var nextHash = RefreshToken.Hash(nextToken);

        stored.Revoke(now, nextHash);

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = stored.UserId,
            TokenHash = nextHash,
            CreatedAt = now,
            ExpiresAt = now.Add(RefreshToken.Lifetime)
        });

        await _db.SaveChangesAsync(cancellationToken);

        var user = await _db.Users.FirstAsync(u => u.Id == stored.UserId, cancellationToken);
        var access = _tokenService.GenerateToken(user.Id, user.Email, user.DisplayName);

        return Result.Success(new AuthResult(user.Id, user.Email, user.DisplayName, access.Token, access.ExpiresAt, nextToken));
    }
}

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Models;
using TaskForge.Domain.Users;

namespace TaskForge.Application.Users.Commands;

public record LoginUserCommand(string Email, string Password) : IRequest<Result<AuthResult>>;

public sealed class LoginUserCommandValidator : AbstractValidator<LoginUserCommand>
{
    public LoginUserCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class LoginUserCommandHandler : IRequestHandler<LoginUserCommand, Result<AuthResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IDateTime _dateTime;

    public LoginUserCommandHandler(
        IApplicationDbContext db,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IDateTime dateTime)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _dateTime = dateTime;
    }

    public async Task<Result<AuthResult>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        // Same failure for "no such user" and "wrong password" so the endpoint
        // cannot be used to enumerate registered emails.
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Result.Failure<AuthResult>(AuthErrors.InvalidCredentials);
        }

        var token = _tokenService.GenerateToken(user.Id, user.Email, user.DisplayName);
        var refreshToken = _tokenService.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = RefreshToken.Hash(refreshToken),
            CreatedAt = _dateTime.UtcNow,
            ExpiresAt = _dateTime.UtcNow.Add(RefreshToken.Lifetime)
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(new AuthResult(user.Id, user.Email, user.DisplayName, token.Token, token.ExpiresAt, refreshToken));
    }
}

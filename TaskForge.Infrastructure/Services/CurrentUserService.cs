using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using TaskForge.Application.Common.Abstractions;

namespace TaskForge.Infrastructure.Services;

/// <summary>
/// Reads the authenticated identity from the HTTP context. Throws if a
/// protected handler runs without a valid principal — fail fast, never
/// silently act as "anonymous".
/// </summary>
public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor) =>
        _httpContextAccessor = httpContextAccessor;

    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

    public int UserId => ClaimValue(ClaimTypes.NameIdentifier) is { } id && int.TryParse(id, out var userId)
        ? userId
        : throw new UnauthorizedAccessException("The current user is not authenticated.");

    public string Email =>
        ClaimValue(ClaimTypes.Email) ?? throw new UnauthorizedAccessException("The current user has no email claim.");

    public string DisplayName =>
        ClaimValue(ClaimTypes.Name) ?? throw new UnauthorizedAccessException("The current user has no name claim.");

    private string? ClaimValue(string claimType) =>
        _httpContextAccessor.HttpContext?.User?.FindFirstValue(claimType);
}

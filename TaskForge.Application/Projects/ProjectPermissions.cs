using TaskForge.Domain.Enums;

namespace TaskForge.Application.Projects;

/// <summary>
/// Authorization rules expressed once, reused by every project/task handler.
/// Keeping them here means a role change cannot silently diverge between
/// endpoints.
/// </summary>
public static class ProjectPermissions
{
    public static bool CanWrite(ProjectRole? role) =>
        role is ProjectRole.Owner or ProjectRole.Admin or ProjectRole.Member;

    public static bool CanManageMembers(ProjectRole? role) =>
        role is ProjectRole.Owner or ProjectRole.Admin;
}

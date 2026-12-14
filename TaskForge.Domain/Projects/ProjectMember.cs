namespace TaskForge.Domain.Projects;

/// <summary>
/// Membership of a user in a project, including the role granted.
/// A separate entity (rather than a many-to-many join) because the role and
/// join timestamp are part of the domain.
/// </summary>
public class ProjectMember : Common.Entity
{
    public int ProjectId { get; private set; }

    public int UserId { get; private set; }

    public Enums.ProjectRole Role { get; private set; }

    public DateTime JoinedAt { get; private set; }

    private ProjectMember()
    {
    }

    public ProjectMember(int projectId, int userId, Enums.ProjectRole role, DateTime joinedAt)
    {
        ProjectId = projectId;
        UserId = userId;
        Role = role;
        JoinedAt = joinedAt;
    }
}

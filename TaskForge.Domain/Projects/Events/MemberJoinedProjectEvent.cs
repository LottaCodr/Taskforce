using TaskForge.Domain.Enums;

namespace TaskForge.Domain.Projects.Events;

public sealed class MemberJoinedProjectEvent : Common.DomainEvent
{
    public int ProjectId { get; }

    public int UserId { get; }

    public ProjectRole Role { get; }

    public MemberJoinedProjectEvent(int projectId, int userId, ProjectRole role)
    {
        ProjectId = projectId;
        UserId = userId;
        Role = role;
    }
}

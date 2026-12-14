namespace TaskForge.Domain.Projects.Events;

public sealed class MemberRemovedFromProjectEvent : Common.DomainEvent
{
    public int ProjectId { get; }

    public int UserId { get; }

    public MemberRemovedFromProjectEvent(int projectId, int userId)
    {
        ProjectId = projectId;
        UserId = userId;
    }
}

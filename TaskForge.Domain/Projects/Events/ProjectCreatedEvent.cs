namespace TaskForge.Domain.Projects.Events;

public sealed class ProjectCreatedEvent : Common.DomainEvent
{
    public int ProjectId { get; }

    public string Name { get; }

    public int OwnerId { get; }

    public ProjectCreatedEvent(int projectId, string name, int ownerId)
    {
        ProjectId = projectId;
        Name = name;
        OwnerId = ownerId;
    }
}

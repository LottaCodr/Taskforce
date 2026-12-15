using TaskForge.Domain.Common;
using TaskForge.Domain.Enums;
using TaskForge.Domain.Projects.Events;

namespace TaskForge.Domain.Projects;

/// <summary>
/// Aggregate root for a project and its membership. Membership rules are
/// enforced here so no entry point (API, integration, background job) can
/// bypass them.
/// </summary>
public class Project : Entity
{
    public string Name { get; private set; } = default!;

    /// <summary>Short human key used to build task identifiers, e.g. "TF-12".</summary>
    public string Key { get; private set; } = default!;

    public int OwnerId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// The number the next task will receive (starts at 1). Claimed
    /// atomically with a conditional UPDATE, so racing creates can never
    /// collide and numbers are never reused.
    /// </summary>
    public int NextTaskNumber { get; private set; }

    private readonly List<ProjectMember> _members = new();

    public IReadOnlyCollection<ProjectMember> Members => _members.AsReadOnly();

    private Project()
    {
    }

    public static Project Create(string name, string key, int ownerId, DateTime createdAt)
    {
        var project = new Project
        {
            Name = name,
            Key = key.ToUpperInvariant(),
            OwnerId = ownerId,
            CreatedAt = createdAt,
            NextTaskNumber = 1
        };

        project._members.Add(new ProjectMember(project.Id, ownerId, ProjectRole.Owner, createdAt));

        project.Raise(new ProjectCreatedEvent(project.Id, project.Name, ownerId));

        return project;
    }

    public ProjectMember AddMember(int userId, ProjectRole role, DateTime at)
    {
        if (_members.Any(m => m.UserId == userId))
        {
            throw new DomainException($"User {userId} is already a member of project {Id}.");
        }

        if (role == ProjectRole.Owner)
        {
            throw new DomainException("A project can have exactly one owner.");
        }

        var member = new ProjectMember(Id, userId, role, at);
        _members.Add(member);

        Raise(new MemberJoinedProjectEvent(Id, userId, role));

        return member;
    }

    public void RemoveMember(int userId)
    {
        var member = _members.FirstOrDefault(m => m.UserId == userId)
            ?? throw new DomainException($"User {userId} is not a member of project {Id}.");

        if (member.Role == ProjectRole.Owner)
        {
            throw new DomainException("The project owner cannot be removed.");
        }

        _members.Remove(member);

        Raise(new MemberRemovedFromProjectEvent(Id, userId));
    }

    public bool IsMember(int userId) => _members.Any(m => m.UserId == userId);

    public ProjectRole? GetRole(int userId) => _members.FirstOrDefault(m => m.UserId == userId)?.Role;

    public string BuildTaskNumber(int sequence) => $"{Key}-{sequence}";
}

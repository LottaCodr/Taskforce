using TaskForge.Domain.Common;
using TaskForge.Domain.Enums;
using TaskForge.Domain.Projects;
using TaskForge.Domain.Projects.Events;
using Xunit;

namespace TaskForge.Tests.Unit;

public class DomainProjectTests
{
    private static Project CreateProject() =>
        Project.Create("Task Forge", "TF", ownerId: 1, createdAt: new DateTime(2026, 1, 1));

    [Fact]
    public void New_project_has_owner_as_member()
    {
        var project = CreateProject();

        Assert.Equal(1, project.OwnerId);
        Assert.True(project.IsMember(1));
        Assert.Equal(ProjectRole.Owner, project.GetRole(1));
        Assert.Equal("TF", project.Key);
    }

    [Fact]
    public void Adding_a_duplicate_member_is_rejected()
    {
        var project = CreateProject();
        project.ClearDomainEvents();

        var ex = Assert.Throws<DomainException>(() => project.AddMember(1, ProjectRole.Member, DateTime.UtcNow));

        Assert.Contains("already a member", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Granting_a_second_owner_is_rejected()
    {
        var project = CreateProject();

        Assert.Throws<DomainException>(() => project.AddMember(2, ProjectRole.Owner, DateTime.UtcNow));
    }

    [Fact]
    public void Adding_a_member_raises_an_event()
    {
        var project = CreateProject();
        project.ClearDomainEvents();

        project.AddMember(2, ProjectRole.Viewer, DateTime.UtcNow);

        var evt = Assert.Single(project.DomainEvents.OfType<MemberJoinedProjectEvent>());
        Assert.Equal(2, evt.UserId);
        Assert.Equal(ProjectRole.Viewer, evt.Role);
    }

    [Fact]
    public void Removing_the_owner_is_rejected()
    {
        var project = CreateProject();

        Assert.Throws<DomainException>(() => project.RemoveMember(1));
    }

    [Fact]
    public void Removing_a_member_raises_an_event()
    {
        var project = CreateProject();
        project.AddMember(2, ProjectRole.Member, DateTime.UtcNow);
        project.ClearDomainEvents();

        project.RemoveMember(2);

        Assert.False(project.IsMember(2));

        var evt = Assert.Single(project.DomainEvents.OfType<MemberRemovedFromProjectEvent>());
        Assert.Equal(2, evt.UserId);
    }

    [Fact]
    public void Task_numbers_use_the_project_key()
    {
        var project = CreateProject();

        Assert.Equal("TF-7", project.BuildTaskNumber(7));
    }
}

using TaskForge.Domain.Common;
using TaskForge.Domain.Labels;
using TaskForge.Domain.Tasks;
using Xunit;

namespace TaskForge.Tests.Unit;

public class DomainLabelTests
{
    private static TaskItem CreateTask() =>
        TaskItem.Create(1, 1, "Write tests", null, TaskPriority.Medium, reporterId: 10, dueDate: null, createdAt: new DateTime(2026, 1, 1));

    [Fact]
    public void Creating_a_label_trims_name_and_color()
    {
        var label = Label.Create(1, "  Bug  ", "  #ff0000  ", new DateTime(2026, 1, 1));

        Assert.Equal("Bug", label.Name);
        Assert.Equal("#ff0000", label.Color);
    }

    [Fact]
    public void An_empty_label_name_is_rejected()
    {
        Assert.Throws<DomainException>(() => Label.Create(1, "  ", null, DateTime.UtcNow));
    }

    [Fact]
    public void SetLabels_replaces_the_set_and_stamps_UpdatedAt()
    {
        var task = CreateTask();
        var bug = Label.Create(1, "Bug", null, DateTime.UtcNow);
        var docs = Label.Create(1, "Docs", null, DateTime.UtcNow);

        task.SetLabels(new[] { bug }, new DateTime(2026, 1, 2));
        Assert.Single(task.Labels);

        task.SetLabels(new[] { docs }, new DateTime(2026, 1, 3));
        Assert.Equal(new[] { docs }, task.Labels);
        Assert.Equal(new DateTime(2026, 1, 3), task.UpdatedAt);
    }

    [Fact]
    public void SetLabels_with_the_same_set_is_a_no_op()
    {
        var task = CreateTask();
        var bug = Label.Create(1, "Bug", null, DateTime.UtcNow);

        task.SetLabels(new[] { bug }, new DateTime(2026, 1, 2));
        var stamped = task.UpdatedAt;

        task.SetLabels(new[] { bug }, new DateTime(2026, 1, 3));

        Assert.Equal(stamped, task.UpdatedAt);
    }

    [Fact]
    public void SetLabels_beyond_the_cap_is_rejected()
    {
        var task = CreateTask();
        var many = Enumerable.Range(0, Label.MaxLabelsPerTask + 1)
            .Select(i => Label.Create(1, $"L{i}", null, DateTime.UtcNow))
            .ToArray();

        Assert.Throws<DomainException>(() => task.SetLabels(many, DateTime.UtcNow));
    }
}

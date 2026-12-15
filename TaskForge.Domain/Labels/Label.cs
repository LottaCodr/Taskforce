using TaskForge.Domain.Common;

namespace TaskForge.Domain.Labels;

/// <summary>
/// A project-scoped label that can be attached to tasks for classification.
/// Names are unique within a project (enforced by the application and by a
/// unique index).
/// </summary>
public class Label : Entity
{
    public const int MaxLabelsPerTask = 20;

    public int ProjectId { get; private set; }

    public string Name { get; private set; } = default!;

    public string? Color { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private Label()
    {
    }

    public static Label Create(int projectId, string name, string? color, DateTime at)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A label name is required.");
        }

        return new Label
        {
            ProjectId = projectId,
            Name = name.Trim(),
            Color = string.IsNullOrWhiteSpace(color) ? null : color.Trim(),
            CreatedAt = at
        };
    }
}

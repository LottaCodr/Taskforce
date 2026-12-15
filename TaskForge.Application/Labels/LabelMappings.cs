namespace TaskForge.Application.Labels;

public static class LabelMappings
{
    public static LabelResult ToResult(this TaskForge.Domain.Labels.Label label) => new(
        label.Id,
        label.Name,
        label.Color);
}

namespace TaskForge.Api.Contracts;

public record RegisterUserRequest(string Email, string DisplayName, string Password);

public record LoginUserRequest(string Email, string Password);

public record RefreshRequest(string RefreshToken);

public record LogoutRequest(string RefreshToken);

public record CreateProjectRequest(string Name, string? Key);

public record AddProjectMemberRequest(string Email, ProjectRole Role);

public record RemoveProjectMemberRequest(string Email);

public record CreateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate);

public record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate);

public record MoveTaskRequest(TaskStatus TargetStatus);

public record AssignTaskRequest(string? AssigneeEmail);

public record AddCommentRequest(string Body);

public record UpdateCommentRequest(string Body);

public record SetTaskLabelsRequest(IReadOnlyCollection<int> LabelIds);

public record CreateLabelRequest(string Name, string? Color);

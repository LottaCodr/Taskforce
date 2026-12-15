namespace TaskForge.Application.Comments;

public sealed record CommentResult(
    int Id,
    int TaskItemId,
    int AuthorId,
    string Body,
    DateTime CreatedAt,
    DateTime? ModifiedAt);

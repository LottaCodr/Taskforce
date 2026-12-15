using TaskForge.Domain.Comments;

namespace TaskForge.Application.Comments;

public static class CommentMappings
{
    public static CommentResult ToResult(this TaskComment comment) => new(
        comment.Id,
        comment.TaskItemId,
        comment.AuthorId,
        comment.Body,
        comment.CreatedAt,
        comment.ModifiedAt);
}

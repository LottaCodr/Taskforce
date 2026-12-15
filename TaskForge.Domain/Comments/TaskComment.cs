using TaskForge.Domain.Common;
using TaskForge.Domain.Comments.Events;

namespace TaskForge.Domain.Comments;

/// <summary>
/// A comment left by a project member on a task. Owns its body invariant and
/// raises events when it is added or deleted, so the outbox can relay them.
/// </summary>
public class TaskComment : Entity
{
    public int TaskItemId { get; private set; }

    public int AuthorId { get; private set; }

    public string Body { get; private set; } = default!;

    public DateTime CreatedAt { get; private set; }

    public DateTime? ModifiedAt { get; private set; }

    private TaskComment()
    {
    }

    public static TaskComment Add(int taskItemId, int authorId, string body, DateTime at)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new DomainException("A comment body is required.");
        }

        var comment = new TaskComment
        {
            TaskItemId = taskItemId,
            AuthorId = authorId,
            Body = body.Trim(),
            CreatedAt = at
        };

        comment.Raise(new TaskCommentAddedEvent(taskItemId, authorId, at));

        return comment;
    }

    public void Edit(string body, DateTime at)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new DomainException("A comment body is required.");
        }

        Body = body.Trim();
        ModifiedAt = at;
    }

    public void MarkDeleted(int deletedById) =>
        Raise(new TaskCommentDeletedEvent(TaskItemId, AuthorId, deletedById));
}

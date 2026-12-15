namespace TaskForge.Domain.Comments.Events;

public sealed class TaskCommentAddedEvent : Common.DomainEvent
{
    public int TaskItemId { get; }

    public int AuthorId { get; }

    public DateTime CommentedAt { get; }

    public TaskCommentAddedEvent(int taskItemId, int authorId, DateTime commentedAt)
    {
        TaskItemId = taskItemId;
        AuthorId = authorId;
        CommentedAt = commentedAt;
    }
}

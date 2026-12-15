namespace TaskForge.Domain.Comments.Events;

public sealed class TaskCommentDeletedEvent : Common.DomainEvent
{
    public int TaskItemId { get; }

    public int AuthorId { get; }

    public int DeletedById { get; }

    public TaskCommentDeletedEvent(int taskItemId, int authorId, int deletedById)
    {
        TaskItemId = taskItemId;
        AuthorId = authorId;
        DeletedById = deletedById;
    }
}

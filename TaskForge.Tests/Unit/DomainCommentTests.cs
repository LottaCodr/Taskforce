using TaskForge.Domain.Common;
using TaskForge.Domain.Comments;
using TaskForge.Domain.Comments.Events;
using Xunit;

namespace TaskForge.Tests.Unit;

public class DomainCommentTests
{
    [Fact]
    public void Adding_a_comment_trims_the_body_and_raises_an_event()
    {
        var comment = TaskComment.Add(42, 7, "  Looks good to me.  ", new DateTime(2026, 1, 1));

        Assert.Equal("Looks good to me.", comment.Body);
        Assert.Equal(42, comment.TaskItemId);
        Assert.Equal(7, comment.AuthorId);
        Assert.Null(comment.ModifiedAt);

        var @event = Assert.IsType<TaskCommentAddedEvent>(Assert.Single(comment.DomainEvents));
        Assert.Equal(42, @event.TaskItemId);
        Assert.Equal(7, @event.AuthorId);
    }

    [Fact]
    public void An_empty_body_is_rejected()
    {
        Assert.Throws<DomainException>(() => TaskComment.Add(42, 7, "   ", DateTime.UtcNow));
    }

    [Fact]
    public void Editing_stamps_ModifiedAt_and_trims()
    {
        var comment = TaskComment.Add(42, 7, "First draft", new DateTime(2026, 1, 1));

        comment.Edit("  Final wording.  ", new DateTime(2026, 1, 2));

        Assert.Equal("Final wording.", comment.Body);
        Assert.Equal(new DateTime(2026, 1, 2), comment.ModifiedAt);
    }

    [Fact]
    public void Deleting_raises_an_event_naming_who_deleted_it()
    {
        var comment = TaskComment.Add(42, 7, "Remove me", new DateTime(2026, 1, 1));
        comment.ClearDomainEvents();

        comment.MarkDeleted(deletedById: 3);

        var @event = Assert.IsType<TaskCommentDeletedEvent>(Assert.Single(comment.DomainEvents));
        Assert.Equal(7, @event.AuthorId);
        Assert.Equal(3, @event.DeletedById);
    }
}

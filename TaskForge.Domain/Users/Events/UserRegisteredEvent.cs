namespace TaskForge.Domain.Users;

public sealed class UserRegisteredEvent : Common.DomainEvent
{
    public int UserId { get; }

    public string Email { get; }

    public string DisplayName { get; }

    public UserRegisteredEvent(int userId, string email, string displayName)
    {
        UserId = userId;
        Email = email;
        DisplayName = displayName;
    }
}

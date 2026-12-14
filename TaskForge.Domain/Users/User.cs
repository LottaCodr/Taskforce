using TaskForge.Domain.Common;

namespace TaskForge.Domain.Users;

public class User : Entity
{
    public string Email { get; private set; } = default!;

    public string DisplayName { get; private set; } = default!;

    public string PasswordHash { get; private set; } = default!;

    public DateTime CreatedAt { get; private set; }

    private User()
    {
    }

    public static User Register(string email, string displayName, string passwordHash, DateTime createdAt)
    {
        var user = new User
        {
            Email = email,
            DisplayName = displayName,
            PasswordHash = passwordHash,
            CreatedAt = createdAt
        };

        user.Raise(new UserRegisteredEvent(user.Id, user.Email, user.DisplayName));

        return user;
    }
}

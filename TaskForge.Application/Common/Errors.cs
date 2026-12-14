using TaskForge.Application.Common.Models;

namespace TaskForge.Application.Common;

public static class AuthErrors
{
    public static readonly Error InvalidCredentials = new("auth.invalid_credentials", "The email or password is incorrect.");

    public static readonly Error DuplicateEmail = new("auth.duplicate_email", "A user with this email already exists.");

    public static readonly Error InvalidToken = new("auth.invalid_token", "The access token is invalid or has expired.");
}

public static class ProjectErrors
{
    public static readonly Error NotFound = new("projects.not_found", "The project was not found.");

    public static readonly Error NotAMember = new("projects.not_a_member", "You are not a member of this project.");

    public static readonly Error CannotRemoveOwner = new("projects.cannot_remove_owner", "The project owner cannot be removed.");

    public static readonly Error DuplicateKey = new("projects.duplicate_key", "A project with this key already exists.");
}

public static class TaskErrors
{
    public static readonly Error NotFound = new("tasks.not_found", "The task was not found.");

    public static readonly Error NotAMember = new("tasks.not_a_member", "You are not a member of this project.");

    public static readonly Error NoWritePermission = new("tasks.no_write_permission", "Your role does not allow modifying tasks.");

    public static readonly Error UserNotFound = new("tasks.user_not_found", "The specified user was not found.");
}

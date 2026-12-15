using TaskForge.Application.Common.Models;

namespace TaskForge.Application.Common;

public static class AuthErrors
{
    public static readonly Error InvalidCredentials = new("auth.invalid_credentials", "The email or password is incorrect.");

    public static readonly Error DuplicateEmail = new("auth.duplicate_email", "A user with this email already exists.");

    public static readonly Error InvalidToken = new("auth.invalid_token", "The access token is invalid or has expired.");

    public static readonly Error InvalidRefreshToken = new("auth.invalid_refresh_token", "The refresh token is invalid, expired or revoked.");

    public static readonly Error RefreshTokenReuse = new("auth.refresh_token_reuse", "This refresh token has already been rotated; sign in again.");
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

public static class CommentErrors
{
    public static readonly Error NotFound = new("comments.not_found", "The comment was not found.");

    public static readonly Error NotAuthor = new("comments.not_author", "Only the comment author can edit it.");

    public static readonly Error NoDeletePermission = new("comments.no_delete_permission", "Only the comment author or a project admin can delete this comment.");
}

public static class LabelErrors
{
    public static readonly Error NotFound = new("labels.not_found", "One or more labels were not found in this project.");

    public static readonly Error DuplicateName = new("labels.duplicate_name", "A label with this name already exists in the project.");

    public static readonly Error NoManagePermission = new("labels.no_manage_permission", "Your role does not allow managing labels.");
}

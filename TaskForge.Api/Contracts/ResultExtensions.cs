using TaskForge.Application.Common.Models;

namespace TaskForge.Api.Contracts;

/// <summary>
/// Small adapters that keep endpoint bodies free of result-branching noise.
/// </summary>
public static class ResultExtensions
{
    public static IResult ToOk<T>(this Result<T> result) =>
        result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Message });

    public static IResult ToNoContent(this Result result) =>
        result.IsSuccess
            ? Results.NoContent()
            : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Message });
}

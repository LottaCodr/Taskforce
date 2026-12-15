using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TaskForge.Application.Common.Abstractions;
using TaskForge.Application.Common.Idempotency;

namespace TaskForge.Api.Middleware;

/// <summary>
/// Makes mutating requests safe to retry. A client that sends an
/// `Idempotency-Key` header gets exactly-once semantics per (key, scope,
/// payload):
///
/// - first request: an in-flight row is inserted (the unique index on
///   (Key, Scope) arbitrates concurrent duplicates), the request runs, and its
///   status + body are stored;
/// - repeat with the same payload: the stored response is replayed verbatim;
/// - repeat with a different payload: 422 `idempotency.payload_mismatch`;
/// - concurrent duplicate while the first is still running: 409
///   `idempotency.in_flight`;
/// - a request that throws frees the key so a retry can run.
///
/// Requests without the header pass through untouched.
/// </summary>
public sealed class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;

    public IdempotencyMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var method = context.Request.Method;

        if (HttpMethods.IsGet(method)
            || HttpMethods.IsHead(method)
            || HttpMethods.IsOptions(method)
            || !context.Request.Headers.TryGetValue("Idempotency-Key", out var keyValues)
            || string.IsNullOrWhiteSpace(keyValues))
        {
            await _next(context);
            return;
        }

        var key = keyValues.ToString().Trim();

        if (key.Length > 255)
        {
            await RejectAsync(context, StatusCodes.Status400BadRequest, "idempotency.invalid_key",
                "Idempotency-Key must be at most 255 characters.");
            return;
        }

        // Hash the payload so the same key with a different body can be told
        // apart from an honest retry. EnableBuffering keeps the body readable
        // by the endpoint after we peek.
        context.Request.EnableBuffering();

        string bodyText;

        using (var reader = new StreamReader(
            context.Request.Body,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            leaveOpen: true))
        {
            bodyText = await reader.ReadToEndAsync();
        }

        context.Request.Body.Position = 0;

        var requestHash = Convert
            .ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(bodyText)))
            .ToLowerInvariant();

        var db = context.RequestServices.GetRequiredService<IApplicationDbContext>();

        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anon";
        var scope = $"{method} {context.Request.Path}:{userId}";

        var record = await db.IdempotencyRecords
            .FirstOrDefaultAsync(r => r.Key == key && r.Scope == scope);

        if (record is not null && record.StatusCode is not null)
        {
            if (record.RequestHash != requestHash)
            {
                await RejectAsync(context, StatusCodes.Status422UnprocessableEntity, "idempotency.payload_mismatch",
                    "This Idempotency-Key was already used with a different payload.");
                return;
            }

            context.Response.StatusCode = record.StatusCode.Value;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsync(record.ResponseBody ?? string.Empty);
            return;
        }

        if (record is not null)
        {
            await RejectAsync(context, StatusCodes.Status409Conflict, "idempotency.in_flight",
                "A request with this Idempotency-Key is still in progress; retry shortly.");
            return;
        }

        var inFlight = new IdempotencyRecord
        {
            Key = key,
            Scope = scope,
            RequestHash = requestHash,
            CreatedAt = DateTime.UtcNow
        };

        db.IdempotencyRecords.Add(inFlight);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The unique (Key, Scope) index means a concurrent request with the
            // same key won the insert race and is running right now.
            await RejectAsync(context, StatusCodes.Status409Conflict, "idempotency.in_flight",
                "A request with this Idempotency-Key is still in progress; retry shortly.");
            return;
        }

        var originalBody = context.Response.Body;

        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
        }
        catch
        {
            // The request never completed: free the key so a retry can run.
            context.Response.Body = originalBody;
            db.IdempotencyRecords.Remove(inFlight);
            await db.SaveChangesAsync();
            throw;
        }

        context.Response.Body = originalBody;

        buffer.Position = 0;
        var responseBody = await new StreamReader(buffer, Encoding.UTF8).ReadToEndAsync();

        inFlight.StatusCode = context.Response.StatusCode;
        inFlight.ResponseBody = responseBody;
        await db.SaveChangesAsync();

        buffer.Position = 0;
        await buffer.CopyToAsync(originalBody);
    }

    private static Task RejectAsync(HttpContext context, int status, string code, string detail) =>
        Results.Problem(
            statusCode: status,
            detail: detail,
            extensions: new Dictionary<string, object?> { ["code"] = code })
        .ExecuteAsync(context);
}

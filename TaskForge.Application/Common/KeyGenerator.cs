using System.Text;

namespace TaskForge.Application.Common;

/// <summary>
/// Derives a short project key from the project name (e.g. "Task Forge" -> "TF").
/// Deterministic and dependency-free so it can be unit tested in isolation.
/// </summary>
public static class KeyGenerator
{
    public static string FromName(string name)
    {
        var words = name
            .Split(new[] { ' ', '-', '_', '.' }, StringSplitOptions.RemoveEmptyEntries);

        var builder = new StringBuilder();

        foreach (var word in words)
        {
            var firstAlphanumeric = word.FirstOrDefault(char.IsLetterOrDigit);

            if (firstAlphanumeric != default)
            {
                builder.Append(char.ToUpperInvariant(firstAlphanumeric));
            }

            if (builder.Length >= 5)
            {
                break;
            }
        }

        if (builder.Length == 0)
        {
            builder.Append("PRJ");
        }

        return builder.ToString();
    }
}

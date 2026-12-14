using TaskForge.Application.Common;
using Xunit;

namespace TaskForge.Tests.Unit;

public class KeyGeneratorTests
{
    [Theory]
    [InlineData("Task Forge", "TF")]
    [InlineData("platform-team", "PT")]
    [InlineData("A", "A")]
    [InlineData("multi word project name", "MWPN")]
    [InlineData("!!!!", "PRJ")]
    public void Generates_expected_keys(string name, string expected)
    {
        Assert.Equal(expected, KeyGenerator.FromName(name));
    }
}

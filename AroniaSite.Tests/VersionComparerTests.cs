using AroniaSite.Cms.Docs;

namespace AroniaSite.Tests;

public sealed class VersionComparerTests
{
    [Fact]
    public void Orders_versions_by_semantic_precedence()
    {
        string[] versions = ["0.1.0", "0.1.0-preview.10", "0.2.0", "0.1.0-preview.5", "0.1.0-preview.4", "0.1.0-preview.9", "0.10.0"];

        var sorted = versions.Order(VersionComparer.Instance).ToArray();

        Assert.Equal(["0.1.0-preview.4", "0.1.0-preview.5", "0.1.0-preview.9", "0.1.0-preview.10", "0.1.0", "0.2.0", "0.10.0"], sorted);
    }
}

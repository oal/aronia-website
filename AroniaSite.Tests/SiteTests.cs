using System.Text.Json.Nodes;
using Aronia;
using Aronia.Testing;
using AroniaSite.Model;

namespace AroniaSite.Tests;

/// <summary>
/// Integration tests on a real Postgres (Testcontainers; rootless Podman works too) with a database cloned per test
/// (docs/spec/11-dx-testing.md#net-aroniatesting).
/// </summary>
public sealed class SiteTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_front_page_resolves_with_its_sections()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page
        {
            Heading = "Home",
            Sections =
            [
                new(new Hero { Headline = "Agents draft.", HeadlineAccent = "People publish." }, "hero"),
                new(new RoleSwitcher
                {
                    Heading = "Aronia for your role",
                    Roles = [new RoleCopy { Role = Role.Editor, Label = "an editor", Lead = "Edit without worrying.", Text = "…" }],
                }, "roles"),
            ],
        }, slug: "home", site: "main");
        await host.PublishAsync(home.Entry.Id);

        var resolved = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/", UriKind.Relative), Ct))!;
        var sections = resolved["entry"]!["fields"]!["sections"]!.AsArray();
        Assert.Equal(["hero", "roleSwitcher"], sections.Select(s => (string?)s!["type"]));
        Assert.Equal("People publish.", (string?)sections[0]!["fields"]!["headlineAccent"]);
        Assert.Equal("editor", (string?)sections[1]!["fields"]!["roles"]![0]!["fields"]!["role"]);
        Assert.Equal("I am", (string?)sections[1]!["fields"]!["lead"]);
    }
}

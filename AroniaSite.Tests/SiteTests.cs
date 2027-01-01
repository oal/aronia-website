using System.Text.Json.Nodes;
using Aronia;
using Aronia.Content;
using Aronia.Operations.Entries;
using Aronia.Reading;
using Aronia.Search;
using Aronia.Testing;
using AroniaSite.Cms.Blog;
using AroniaSite.Cms.Docs;
using AroniaSite.Model;
using Microsoft.Extensions.DependencyInjection;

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
                new(new VideoHero
                {
                    Headline = "A CMS for people and agents",
                    Videos = [new HeroVideo { Audience = VideoAudience.Editors, Heading = "For editors", Text = "Write a post.", YouTubeId = "XjMXV63Zu58", Length = "1:53" }],
                }, "videos"),
                new(new AdminTour
                {
                    Headline = "A CMS for people and agents",
                    Jobs = [new TourJob { Scene = AdminScene.Review, Name = "Review a change", Text = "See every field before and after." }],
                }, "tour"),
                new(new RecordDemo
                {
                    Heading = "Write a C# record",
                    Anchor = "model",
                    RulesHeading = "Fields can also carry privacy and access rules.",
                    PersonalDataHeading = "Personal information is scrubbed at the source.",
                    MembersHeading = "Members-only fields are omitted, not blanked.",
                }, "record"),
                new(new Operations
                {
                    Heading = "Open to agents too",
                    Items = [new OperationRow { Action = "Edit a field", Tool = "update_entry", Command = "aronia set" }],
                }, "operations"),
                new(new Speed { Heading = "An article in {time}", Anchor = "speed" }, "speed"),
                new(new ProjectBuilder { Heading = "Start a project", Anchor = "start", TemplateVersion = "0.1.0-preview.9" }, "start"),
            ],
        }, slug: "home", site: "main");
        await host.PublishAsync(home.Entry.Id);

        var resolved = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/", UriKind.Relative), Ct))!;
        var sections = resolved["entry"]!["fields"]!["sections"]!.AsArray();
        Assert.Equal(["videoHero", "adminTour", "recordDemo", "operations", "speed", "projectBuilder"], sections.Select(s => (string?)s!["type"]));
        Assert.Equal("editors", (string?)sections[0]!["fields"]!["videos"]![0]!["fields"]!["audience"]);
        Assert.Equal("review", (string?)sections[1]!["fields"]!["jobs"]![0]!["fields"]!["scene"]);
        Assert.Equal("model", (string?)sections[2]!["fields"]!["anchor"]);
        Assert.Equal("Personal information is scrubbed at the source.", (string?)sections[2]!["fields"]!["personalDataHeading"]);
        Assert.Equal("Members-only fields are omitted, not blanked.", (string?)sections[2]!["fields"]!["membersHeading"]);
        Assert.Equal("update_entry", (string?)sections[3]!["fields"]!["items"]![0]!["fields"]!["tool"]);
        Assert.Equal("0.1.0-preview.9", (string?)sections[5]!["fields"]!["templateVersion"]);
    }

    [Fact]
    public async Task Docs_nest_under_the_docs_index_and_releases_mount_under_the_release_notes()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var topics = await host.CreateAsync(new DocPage { Heading = "Topic guides" }, slug: "topics", parent: docs.Entry.Id, site: "main");
        var guide = await host.CreateAsync(new DocPage { Heading = "The content model" }, slug: "content-model", parent: topics.Entry.Id, site: "main");
        var changelog = await host.CreateAsync(new ChangelogPage { Heading = "Release notes" }, slug: "release-notes", parent: home.Entry.Id, site: "main");
        var settings = await host.CreateAsync(new SiteSettings { Changelog = changelog.Entry.Id }, site: "main");
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, topics.Entry.Id, guide.Entry.Id, changelog.Entry.Id, settings.Entry.Id })
        {
            await host.PublishAsync(id);
        }

        var release = await host.CreateAsync(new Release { Version = "0.1.0-preview.1", ReleasedOn = new DateOnly(2026, 12, 8) }, slug: "0-1-0-preview-1", site: "main");
        await host.PublishAsync(release.Entry.Id);

        var resolvedGuide = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/docs/topics/content-model", UriKind.Relative), Ct))!;
        Assert.Equal("docPage", (string?)resolvedGuide["entry"]!["type"]);
        Assert.Equal(["page", "docsIndex", "docPage"], resolvedGuide["breadcrumbs"]!.AsArray().Select(b => (string?)b!["type"]));

        var resolvedRelease = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/release-notes/0-1-0-preview-1", UriKind.Relative), Ct))!;
        Assert.Equal("release", (string?)resolvedRelease["entry"]!["type"]);
        Assert.Equal("2026-12-08", (string?)resolvedRelease["entry"]!["fields"]!["releasedOn"]);

        // A docs page belongs under the docs index, not anywhere else in the tree.
        await Assert.ThrowsAnyAsync<Exception>(() => host.CreateAsync(new DocPage { Heading = "Stray" }, slug: "stray", parent: home.Entry.Id, site: "main"));
    }

    [Fact]
    public async Task Children_carry_the_tags_of_the_pages_shown_not_of_every_docs_page()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var topics = await host.CreateAsync(new DocPage { Heading = "Topic guides" }, slug: "topics", parent: docs.Entry.Id, site: "main");
        var howto = await host.CreateAsync(new DocPage { Heading = "How-to guides" }, slug: "how-to", parent: docs.Entry.Id, site: "main");
        var routes = await host.CreateAsync(new DocPage { Heading = "Routes", Summary = "Addresses." }, slug: "routes", parent: topics.Entry.Id, site: "main");
        var agents = await host.CreateAsync(new DocPage { Heading = "Agents", Summary = "Ways to work." }, slug: "agents", parent: topics.Entry.Id, site: "main");
        var cdn = await host.CreateAsync(new DocPage { Heading = "CDN", Summary = "Caching." }, slug: "cdn", parent: howto.Entry.Id, site: "main");
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, topics.Entry.Id, howto.Entry.Id, routes.Entry.Id, agents.Entry.Id, cdn.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        async Task<(IReadOnlyList<string?> Summaries, IReadOnlyList<string> Tags)> ReadAsync(Guid parent)
        {
            var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
            var children = await DocsReading.ChildrenAsync(site, parent, Ct);
            return ([.. children.Select(c => c.Summary)], site.CacheTags);
        }

        // Every docs publish purges the list's tag, so a Markdown view must not carry it. The tree's tag stays: a page added below purges it.
        var (none, leafTags) = await ReadAsync(agents.Entry.Id);
        Assert.Empty(none);
        Assert.DoesNotContain("l:main:docPage:en", leafTags);
        Assert.Contains("r:main:en", leafTags);
        Assert.DoesNotContain($"e:{routes.Entry.Id}", leafTags);

        // A page with others under it carries theirs, whose summaries it shows, and no other page's.
        var (shown, tags) = await ReadAsync(topics.Entry.Id);
        Assert.Equal(["Addresses.", "Ways to work."], shown);
        Assert.DoesNotContain("l:main:docPage:en", tags);
        Assert.Contains("r:main:en", tags);
        Assert.Contains($"e:{routes.Entry.Id}", tags);
        Assert.Contains($"e:{agents.Entry.Id}", tags);
        Assert.DoesNotContain($"e:{cdn.Entry.Id}", tags);
    }

    [Fact]
    public async Task Recently_updated_lists_the_newest_guides_without_the_kind_pages()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        async Task PublishAsync(Guid id)
        {
            host.Clock.Advance(TimeSpan.FromSeconds(1));
            await host.PublishAsync(id);
        }
        async Task RepublishAsync(Guid id, string summary)
        {
            host.Clock.Advance(TimeSpan.FromSeconds(1));
            await host.ExecuteAsync(new UpdateEntry { Entry = new EntryRef(id), Set = new JsonObject { ["summary"] = summary } });
            await PublishAsync(id);
        }

        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        await PublishAsync(home.Entry.Id);
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        await PublishAsync(docs.Entry.Id);
        var topics = await host.CreateAsync(new DocPage { Heading = "Topic guides" }, slug: "topics", parent: docs.Entry.Id, site: "main");
        var howto = await host.CreateAsync(new DocPage { Heading = "How-to guides" }, slug: "how-to", parent: docs.Entry.Id, site: "main");
        var reference = await host.CreateAsync(new DocPage { Heading = "Reference" }, slug: "reference", parent: docs.Entry.Id, site: "main");
        await PublishAsync(topics.Entry.Id);
        await PublishAsync(howto.Entry.Id);
        await PublishAsync(reference.Entry.Id);
        var routes = await host.CreateAsync(new DocPage { Heading = "Pages and routes", Summary = "Addresses." }, slug: "routes", parent: topics.Entry.Id, site: "main");
        var cdn = await host.CreateAsync(new DocPage { Heading = "Put a CDN in front", Summary = "Caching." }, slug: "cdn", parent: howto.Entry.Id, site: "main");
        var query = await host.CreateAsync(new DocPage { Heading = "Query API", Summary = "Queries." }, slug: "query", parent: reference.Entry.Id, site: "main");
        var part = await host.CreateAsync(new DocPage { Heading = "Automatic redirects", Summary = "Old links keep working." }, slug: "redirects", parent: routes.Entry.Id, site: "main");

        // cdn and query share a timestamp, so their title breaks the tie.
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.PublishAsync(cdn.Entry.Id);
        await host.PublishAsync(query.Entry.Id);
        await PublishAsync(routes.Entry.Id);
        // Republishing an older guide moves it up; a depth-3 part belongs to its top-level kind.
        await RepublishAsync(routes.Entry.Id, "Where pages live.");
        await PublishAsync(part.Entry.Id);
        // All the kind hubs become newer than every guide; none of them may take a place in the list.
        await RepublishAsync(topics.Entry.Id, "Concepts.");
        await RepublishAsync(howto.Entry.Id, "Tasks.");
        await RepublishAsync(reference.Entry.Id, "Lookup.");

        var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        var tree = await DocsReading.TreeAsync(site, docs.Entry.Id, null, null, Ct);
        var recent = await DocsReading.RecentlyUpdatedAsync(site, tree, 4, Ct);

        Assert.Equal(["Automatic redirects", "Pages and routes", "Put a CDN in front", "Query API"], recent.Select(doc => doc.Title));
        Assert.Equal(["Topic guide", "Topic guide", "How-to guide", "Reference"], recent.Select(doc => doc.Kind));
        Assert.Equal("Where pages live.", recent[1].Summary);
        Assert.Equal("/docs/topics/routes", recent[1].Url);
        Assert.DoesNotContain(recent, doc => doc.Title is "Topic guides" or "How-to guides" or "Reference");
        Assert.Empty(await DocsReading.RecentlyUpdatedAsync(site, tree, 0, Ct));
    }

    [Fact]
    public async Task Front_end_variants_written_as_Markdown_directives_are_variant_components()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        const string body = """
            Add a template for the post.

            :::variant{for=headless}
            Register it in `web/src/templates/index.ts`:

            ```ts
            post: PostTemplate,
            ```
            :::

            :::variant{for=razor}
            Add `Templates/PostTemplate.razor`.
            :::
            """;
        var guide = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject { ["slug"] = "render-it", ["heading"] = "Render it", ["body"] = new JsonObject { ["$markdown"] = body } },
        });
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, guide.Entry.Id })
        {
            await host.PublishAsync(id);
        }

        var resolved = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/docs/render-it", UriKind.Relative), Ct))!;
        var blocks = resolved["entry"]!["fields"]!["body"]!["content"]!.AsArray();
        var variants = blocks.Where(b => (string?)b!["attrs"]?["componentType"] == "variant").Select(b => b!["attrs"]!["fields"]!).ToList();
        Assert.Equal(["headless", "razor"], variants.Select(v => (string?)v["for"]));
        // The directive's body is the variant's text, its fenced code included.
        Assert.Equal(["paragraph", "codeBlock"], variants[0]["text"]!["content"]!.AsArray().Select(n => (string?)n!["type"]));
    }

    [Fact]
    public async Task Diagrams_are_mermaid_code_blocks_and_stay_fences_in_Markdown()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        const string fence = """
            ```mermaid
            flowchart TD
                accTitle: Who reaches the host
                editor([Editor]) -->|"drafts & edits"| host[Aronia<br/>host]

                host --> db[(Postgres)]
            ```
            """;
        var guide = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject { ["slug"] = "diagram", ["heading"] = "Diagram", ["body"] = new JsonObject { ["$markdown"] = fence } },
        });
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, guide.Entry.Id })
        {
            await host.PublishAsync(id);
        }

        var resolved = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/docs/diagram", UriKind.Relative), Ct))!;
        var body = resolved["entry"]!["fields"]!["body"]!.AsObject();
        // The language that CodeBlockView draws as a diagram.
        Assert.Equal("mermaid", (string?)body["content"]![0]!["attrs"]!["language"]);
        // What the Markdown views write it with: the source comes back as it was.
        Assert.Equal(fence.ReplaceLineEndings("\n"), MarkdownWriter.Write(body).Trim());
    }

    [Fact]
    public async Task Admin_screenshots_written_as_Markdown_directives_are_adminShot_components()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        const string body = """
            :::adminShot{shot=media pins="upload view"}
            1. **Upload files:** or drop them on the page.
            2. **Grid or list.**
            :::
            """;
        var guide = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject { ["slug"] = "media", ["heading"] = "Media", ["body"] = new JsonObject { ["$markdown"] = body } },
        });
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, guide.Entry.Id })
        {
            await host.PublishAsync(id);
        }

        var resolved = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/docs/media", UriKind.Relative), Ct))!;
        var shot = resolved["entry"]!["fields"]!["body"]!["content"]![0]!["attrs"]!;
        Assert.Equal("adminShot", (string?)shot["componentType"]);
        Assert.Equal("media", (string?)shot["fields"]!["shot"]);
        Assert.Equal("upload view", (string?)shot["fields"]!["pins"]);
        // The directive's body is the text: the list that says what each pin is.
        Assert.Equal(["orderedList"], shot["fields"]!["text"]!["content"]!.AsArray().Select(n => (string?)n!["type"]));

        // Pins are names separated by single spaces, as the package names them: a draft may hold others, but it can't publish.
        var bad = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject { ["slug"] = "bad", ["heading"] = "Bad", ["body"] = new JsonObject { ["$markdown"] = ":::adminShot{shot=media pins=\"upload, view\"}\n:::" } },
        });
        await Assert.ThrowsAnyAsync<Exception>(() => host.PublishAsync(bad.Entry.Id));
    }

    [Fact]
    public async Task The_docs_search_finds_half_typed_words_and_links_to_the_heading_they_are_under()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var topics = await host.CreateAsync(new DocPage { Heading = "Topic guides" }, slug: "topics", parent: docs.Entry.Id, site: "main");
        const string body = """
            Every page has a path.

            ## Anchored routes

            A route follows its page when it moves.

            ## Automatic redirects

            :::callout{tone=tip title="Old links keep working"}
            A moved page leaves a redirect behind.
            :::

            ## Automatic redirects

            The same heading again, about webhooks.
            """;
        var guide = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(topics.Entry.Id),
            Target = "shared",
            Fields = new JsonObject
            {
                ["slug"] = "routes", ["heading"] = "Pages and routes", ["summary"] = "How pages get their addresses.",
                ["body"] = new JsonObject { ["$markdown"] = body },
            },
        });
        var changelog = await host.CreateAsync(new ChangelogPage { Heading = "Release notes" }, slug: "release-notes", parent: home.Entry.Id, site: "main");
        var settings = await host.CreateAsync(new SiteSettings { Changelog = changelog.Entry.Id }, site: "main");
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, topics.Entry.Id, guide.Entry.Id, changelog.Entry.Id, settings.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        var release = await host.CreateAsync(new Release { Version = "0.1.0", ReleasedOn = new DateOnly(2026, 12, 8), Summary = "Webhooks are signed." },
            slug: "0-1-0", site: "main");
        await host.PublishAsync(release.Entry.Id);
        await host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct);
        var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);

        // A half-typed word, matched in a callout: the result links to the heading above it, its place in the docs named.
        var found = Assert.Single(await DocsSearch.FindAsync(site, "redir", 8, Ct));
        Assert.Equal(("Pages and routes", "/docs/topics/routes#automatic-redirects", "Topic guides", "Automatic redirects"), (found.Title, found.Url, found.Kind, found.Section));
        Assert.Contains(found.Parts(), part => part is { Match: true, Text: "redirect" });

        // A heading that comes twice gets the anchor the page gives the second one; a release is in the release notes.
        var results = await DocsSearch.FindAsync(site, "webhoo", 8, Ct);
        Assert.Equal(["/docs/topics/routes#automatic-redirects-2", "/release-notes/0-1-0"], results.Select(r => r.Url).Order());
        Assert.Equal("Release notes", results.Single(r => r.Url.StartsWith("/release-notes", StringComparison.Ordinal)).Kind);

        // A match above the first heading links to the page; nothing to search for finds nothing.
        Assert.Equal("/docs/topics/routes", Assert.Single(await DocsSearch.FindAsync(site, "path", 8, Ct)).Url);
        Assert.Empty(await DocsSearch.FindAsync(site, "   ", 8, Ct));
        Assert.Empty(await DocsSearch.FindAsync(site, "\"", 8, Ct));

        // What an answer shows is tagged: the page found, and the docs page whose title names its place ("Topic guides").
        var fresh = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        Assert.Single(await DocsSearch.FindAsync(fresh, "redir", 8, Ct));
        Assert.Contains($"e:{guide.Entry.Id}", fresh.CacheTags);

        Assert.Contains($"e:{topics.Entry.Id}", fresh.CacheTags);

        // Anchors are kept until the page is published again: a renamed heading gets its new one then.
        await host.ExecuteAsync(new UpdateEntry
        {
            Entry = new EntryRef(guide.Entry.Id),
            Target = "shared",
            Set = new JsonObject { ["body"] = new JsonObject { ["$markdown"] = body.Replace("## Automatic redirects", "## Old addresses", StringComparison.Ordinal) } },
        });
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.PublishAsync(guide.Entry.Id);
        await host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct);
        var later = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        Assert.Equal("/docs/topics/routes#old-addresses", Assert.Single(await DocsSearch.FindAsync(later, "leaves", 8, Ct)).Url);
    }

    [Fact]
    public async Task Search_facets_count_each_kind_before_filtering_and_filter_by_kind()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var topics = await host.CreateAsync(new DocPage { Heading = "Topic guides" }, slug: "topics", parent: docs.Entry.Id, site: "main");
        var howTo = await host.CreateAsync(new DocPage { Heading = "How-to guides" }, slug: "how-to", parent: docs.Entry.Id, site: "main");
        async Task<Guid> GuideAsync(Guid parent, string slug, string heading, string body)
        {
            var created = await host.ExecuteAsync(new CreateEntry
            {
                Type = "docPage",
                Site = "main",
                Parent = new EntryRef(parent),
                Target = "shared",
                Fields = new JsonObject
                {
                    ["slug"] = slug, ["heading"] = heading, ["summary"] = "About Azure.",
                    ["body"] = new JsonObject { ["$markdown"] = body },
                },
            });
            return created.Entry.Id;
        }
        var topicGuide = await GuideAsync(topics.Entry.Id, "routes", "Routes on Azure", "Azure routes follow the page.");
        var howToGuide = await GuideAsync(howTo.Entry.Id, "deploy", "Deploy to Azure", "Deploy to Azure, then check it.");
        var changelog = await host.CreateAsync(new ChangelogPage { Heading = "Release notes" }, slug: "release-notes", parent: home.Entry.Id, site: "main");
        var settings = await host.CreateAsync(new SiteSettings { Changelog = changelog.Entry.Id }, site: "main");
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, topics.Entry.Id, howTo.Entry.Id, topicGuide, howToGuide, changelog.Entry.Id, settings.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        var release = await host.CreateAsync(new Release { Version = "0.1.0", ReleasedOn = new DateOnly(2026, 12, 8), Summary = "Azure storage is new." },
            slug: "0-1-0", site: "main");
        await host.PublishAsync(release.Entry.Id);
        await host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct);
        var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);

        var all = await DocsSearch.FindPageAsync(site, "azure", 50, null, cancellationToken: Ct);
        Assert.Equal(3, all.Total);
        Assert.Equal(3, all.Results.Count);
        Assert.Equal(1, all.Facets.Single(facet => facet.Slug == "topic-guides").Count);
        Assert.Equal("Topic guides", all.Facets.Single(facet => facet.Slug == "topic-guides").Label);
        Assert.Equal(1, all.Facets.Single(facet => facet.Slug == "how-to-guides").Count);
        Assert.Equal(1, all.Facets.Single(facet => facet.Slug == "release-notes").Count);
        Assert.DoesNotContain(all.Facets, facet => facet.Selected);

        // One kind only: the counts still name the whole query, and only that kind's result shows.
        var filtered = await DocsSearch.FindPageAsync(site, "azure", 50, ["how-to-guides"], cancellationToken: Ct);
        Assert.Equal(["Deploy to Azure"], filtered.Results.Select(result => result.Title));
        Assert.Equal(3, filtered.Total);
        Assert.True(filtered.Facets.Single(facet => facet.Slug == "how-to-guides").Selected);
        Assert.False(filtered.Facets.Single(facet => facet.Slug == "topic-guides").Selected);
        Assert.Equal(1, filtered.Facets.Single(facet => facet.Slug == "topic-guides").Count);

        // Two kinds together show both; an unknown kind is ignored.
        Assert.Equal(2, (await DocsSearch.FindPageAsync(site, "azure", 50, ["topic-guides", "release-notes"], cancellationToken: Ct)).Results.Count);
        Assert.Equal(3, (await DocsSearch.FindPageAsync(site, "azure", 50, ["no-such-kind"], cancellationToken: Ct)).Results.Count);

        // Comma-separated values, in any case, without duplicates.
        Assert.Equal(["how-to-guides", "topic-guides"], DocsSearch.CleanSlugs(["How-To-Guides, topic-guides", "how-to-guides"]));
        Assert.Empty((await DocsSearch.FindPageAsync(site, "   ", 50, null, cancellationToken: Ct)).Facets);
    }

    [Fact]
    public async Task Tags_list_their_pages_by_kind_and_filter_the_search()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var topics = await host.CreateAsync(new DocPage { Heading = "Topic guides" }, slug: "topics", parent: docs.Entry.Id, site: "main");
        var howTo = await host.CreateAsync(new DocPage { Heading = "How-to guides" }, slug: "how-to", parent: docs.Entry.Id, site: "main");
        var tagsPage = await host.CreateAsync(new DocTagsPage { Heading = "Tags" }, slug: "tags", parent: docs.Entry.Id, site: "main");
        var settings = await host.CreateAsync(new SiteSettings { DocTags = tagsPage.Entry.Id }, site: "main");
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, topics.Entry.Id, howTo.Entry.Id, tagsPage.Entry.Id, settings.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        var caching = await host.CreateAsync(new DocTag { Name = "Caching", Text = "What is kept." }, slug: "caching", site: "main");
        var unused = await host.CreateAsync(new DocTag { Name = "Unused", Text = "On no page." }, slug: "unused", site: "main");
        await host.PublishAsync(caching.Entry.Id);
        await host.PublishAsync(unused.Entry.Id);
        var topic = await host.CreateAsync(new DocPage { Heading = "Azure caches", Subject = DocSubject.FrontEnds, Tags = [caching.Entry.Id] }, slug: "caches", parent: topics.Entry.Id, site: "main");
        var guide = await host.CreateAsync(new DocPage { Heading = "Cache on Azure", Subject = DocSubject.DeployAndOperate, Tags = [caching.Entry.Id] }, slug: "cache", parent: howTo.Entry.Id, site: "main");
        var other = await host.CreateAsync(new DocPage { Heading = "Azure sign-in", Subject = DocSubject.AccessAndSecurity }, slug: "sign-in", parent: howTo.Entry.Id, site: "main");
        foreach (var id in new[] { topic.Entry.Id, guide.Entry.Id, other.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        await host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct);
        var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);

        var tag = Assert.Single(await DocsReading.TagsAsync(site, Ct));
        Assert.Equal(("Caching", "/docs/tags/caching", 2), (tag.Title, tag.Url, tag.Count));
        var (tree, groups) = await DocsReading.TaggedAsync(site, caching.Entry.Id, Ct);
        Assert.Equal(["Topic guides: Azure caches", "How-to guides: Cache on Azure"], groups.Select(group => $"{group.Title}: {string.Join(", ", group.Pages.Select(page => page.Title))}"));

        // The list of tags is in the tree, but isn't a kind.
        Assert.Contains(tree!.Children, child => child.Title == "Tags");
        Assert.Equal(["Topic guides", "How-to guides"], tree.Kinds.Select(kind => kind.Title));

        // A topic of the docs' front page lists its subject's pages.
        var listed = Assert.Single(DocsReading.PagesOf(new DocGroup { Title = "Deploy", Subject = DocSubject.DeployAndOperate }, tree));
        Assert.Equal(("How-to guides", "Cache on Azure"), (listed.Title, Assert.Single(listed.Pages).Title));

        var all = await DocsSearch.FindPageAsync(site, "azure", 50, null, cancellationToken: Ct);
        Assert.Equal(3, all.Results.Count);
        Assert.Equal(("caching", 2, false), all.Tags.Select(facet => (facet.Slug, facet.Count, facet.Selected)).Single());
        var tagged = await DocsSearch.FindPageAsync(site, "azure", 50, null, ["caching"], Ct);
        Assert.Equal(["Azure caches", "Cache on Azure"], tagged.Results.Select(result => result.Title).Order());
        Assert.True(Assert.Single(tagged.Tags).Selected);
        var both = await DocsSearch.FindPageAsync(site, "azure", 50, ["how-to-guides"], ["caching"], Ct);
        Assert.Equal(["Cache on Azure"], both.Results.Select(result => result.Title));
        Assert.Equal(3, (await DocsSearch.FindPageAsync(site, "azure", 50, null, ["no-such-tag"], Ct)).Results.Count);
    }

    [Fact]
    public async Task A_result_found_in_one_front_ends_text_asks_for_that_front_end()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var page = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(docs.Entry.Id),
            Target = "shared",
            Fields = new JsonObject
            {
                ["slug"] = "pages", ["heading"] = "Render pages", ["summary"] = "Write a component in Razor or Astro.",
                ["body"] = new JsonObject
                {
                    ["$markdown"] = """
                        Everyone writes a template.

                        ## Write it

                        :::variant{for=headless}
                        Export a `component` from the file.
                        :::

                        :::variant{for=razor}
                        Inherit `PageTemplate` in the component.
                        :::
                        """,
                },
            },
        });
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, page.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        await host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct);
        var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);

        var razor = Assert.Single(await DocsSearch.FindAsync(site, "inherit", 8, Ct));
        Assert.Equal(["razor"], razor.FrontEnds);
        Assert.Equal("/docs/pages?frontend=razor#write-it", razor.Url);
        Assert.Equal(["tanstack", "astro"], Assert.Single(await DocsSearch.FindAsync(site, "export", 8, Ct)).FrontEnds);
        Assert.Equal("/docs/pages", Assert.Single(await DocsSearch.FindAsync(site, "everyone", 8, Ct)).Url);
        // The summary is every reader's, and so is an excerpt with a match in each front end's text.
        Assert.Empty(Assert.Single(await DocsSearch.FindAsync(site, "astro", 8, Ct)).FrontEnds);
        Assert.Empty(Assert.Single(await DocsSearch.FindAsync(site, "export inherit", 8, Ct)).FrontEnds);
    }

    [Fact]
    public async Task Search_facets_deduplicate_kinds_by_slug()
    {
        // Two hubs whose titles slugify the same way are one facet, not two checkboxes with the same value.
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var first = await host.CreateAsync(new DocPage { Heading = "Release Notes" }, slug: "release-notes-a", parent: docs.Entry.Id, site: "main");
        var second = await host.CreateAsync(new DocPage { Heading = "Release notes" }, slug: "release-notes-b", parent: docs.Entry.Id, site: "main");
        var guide = await host.ExecuteAsync(new CreateEntry
        {
            Type = "docPage",
            Site = "main",
            Parent = new EntryRef(second.Entry.Id),
            Target = "shared",
            Fields = new JsonObject
            {
                ["slug"] = "azure", ["heading"] = "Azure notes", ["summary"] = "About Azure.",
                ["body"] = new JsonObject { ["$markdown"] = "Azure notes follow the page." },
            },
        });
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, first.Entry.Id, second.Entry.Id, guide.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        await host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct);
        var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);

        var page = await DocsSearch.FindPageAsync(site, "azure", 50, ["release-notes"], cancellationToken: Ct);
        Assert.Single(page.Facets, facet => facet.Slug == "release-notes");
        Assert.Equal(["Azure notes"], page.Results.Select(result => result.Title));
        Assert.True(page.Facets.Single(facet => facet.Slug == "release-notes").Selected);
    }

    [Fact]
    public async Task Search_facets_scan_past_one_search_page()
    {
        // More than 50 hits: HitsAsync pages on, so the total and facet count name all of them, while the page shows 50.
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var docs = await host.CreateAsync(new DocsIndex { Heading = "Documentation" }, slug: "docs", parent: home.Entry.Id, site: "main");
        var topics = await host.CreateAsync(new DocPage { Heading = "Topic guides" }, slug: "topics", parent: docs.Entry.Id, site: "main");
        foreach (var id in new[] { home.Entry.Id, docs.Entry.Id, topics.Entry.Id })
        {
            await host.PublishAsync(id);
        }
        for (var n = 1; n <= 55; n++)
        {
            var created = await host.ExecuteAsync(new CreateEntry
            {
                Type = "docPage",
                Site = "main",
                Parent = new EntryRef(topics.Entry.Id),
                Target = "shared",
                Fields = new JsonObject
                {
                    ["slug"] = $"azure-{n}", ["heading"] = $"Azure page {n}", ["summary"] = "About Azure.",
                    ["body"] = new JsonObject { ["$markdown"] = $"Azure page {n}." },
                },
            });
            await host.PublishAsync(created.Entry.Id);
        }
        await host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct);
        var site = await host.Services.GetRequiredService<SiteReaders>().OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);

        var page = await DocsSearch.FindPageAsync(site, "azure", 50, null, cancellationToken: Ct);
        Assert.Equal(55, page.Total);
        Assert.Equal(50, page.Results.Count);
        Assert.Equal(55, page.Facets.Single(facet => facet.Slug == "topic-guides").Count);
    }

    [Fact]
    public void A_long_query_is_cut_between_characters_never_inside_one()
    {
        var query = new string('a', DocsSearch.MaxLength - 1) + "😀";
        Assert.Equal(new string('a', DocsSearch.MaxLength - 1), DocsSearch.Clean(query));
        Assert.Equal("route", DocsSearch.Clean("  route\u0000"));
    }

    [Fact]
    public async Task Blog_posts_nest_under_the_blog_page_and_HasPosts_tracks_published_posts()
    {
        await using var host = await AroniaTestHost.StartAsync<SiteModel>(cms => cms.AddSite<MainSite>());
        var home = await host.CreateAsync(new Page { Heading = "Home" }, slug: "home", site: "main");
        var blog = await host.CreateAsync(new BlogIndex { Heading = "Blog", Intro = "Longer essays." }, slug: "blog", parent: home.Entry.Id, site: "main");
        foreach (var id in new[] { home.Entry.Id, blog.Entry.Id })
        {
            await host.PublishAsync(id);
        }

        var readers = host.Services.GetRequiredService<SiteReaders>();
        var before = await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        Assert.False(await BlogReading.HasPostsAsync(before, Ct));
        Assert.Equal(blog.Entry.Id, await BlogReading.HiddenBlogIndexIdAsync(before, Ct));

        // A draft post does not make the blog visible to public visitors.
        var author = await host.CreateAsync(new Author { Name = "Olav", Role = "Creator of Aronia" }, site: "main");
        await host.PublishAsync(author.Entry.Id);

        var newer = await host.CreateAsync(new BlogPost
        {
            Heading = "One operation catalog",
            PublishedOn = new DateOnly(2026, 12, 18),
            Author = author.Entry.Id,
            Summary = "Why HTTP, CLI, and MCP share one catalog.",
        }, slug: "one-operation-catalog", parent: blog.Entry.Id, site: "main");

        var withDraftOnly = await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        Assert.False(await BlogReading.HasPostsAsync(withDraftOnly, Ct));

        var older = await host.CreateAsync(new BlogPost
        {
            Heading = "Content types as C# records",
            PublishedOn = new DateOnly(2026, 12, 9),
            Summary = "Schemas in code.",
        }, slug: "content-types-as-records", parent: blog.Entry.Id, site: "main");

        await host.PublishAsync(older.Entry.Id);
        await host.PublishAsync(newer.Entry.Id);

        var after = await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        Assert.True(await BlogReading.HasPostsAsync(after, Ct));
        Assert.Null(await BlogReading.HiddenBlogIndexIdAsync(after, Ct));

        var posts = await BlogReading.PostsAsync(after, Ct);
        Assert.Equal(["One operation catalog", "Content types as C# records"], posts.Select(p => p.Entry.Heading));
        var resolvedAuthor = await BlogReading.AuthorOfAsync(after, posts[0].Entry.Author, Ct);
        Assert.Equal(("Olav", "Creator of Aronia"), (resolvedAuthor?.Entry.Name, resolvedAuthor?.Entry.Role));

        var resolved = JsonNode.Parse(await host.Query.GetStringAsync(new Uri("sites/main/resolve?path=/blog/one-operation-catalog", UriKind.Relative), Ct))!;
        Assert.Equal("blogPost", (string?)resolved["entry"]!["type"]);
        Assert.Equal("2026-12-18", (string?)resolved["entry"]!["fields"]!["publishedOn"]);
        Assert.Equal(["page", "blogIndex"], resolved["breadcrumbs"]!.AsArray().Select(b => (string?)b!["type"]));

        // A blog post belongs under the blog page, not anywhere else in the tree.
        await Assert.ThrowsAnyAsync<Exception>(() => host.CreateAsync(
            new BlogPost { Heading = "Stray", PublishedOn = new DateOnly(2026, 12, 1) },
            slug: "stray", parent: home.Entry.Id, site: "main"));

        await host.Services.GetRequiredService<SearchIndexer>().RunAsync(Ct);
        var searchSite = await readers.OpenAsync(new ReadRequest { Site = "main" }, cancellationToken: Ct);
        var hit = Assert.Single(await DocsSearch.FindAsync(searchSite, "catalog", 8, Ct));
        Assert.Equal(("One operation catalog", "/blog/one-operation-catalog", "Blog"), (hit.Title, hit.Url, hit.Kind));
    }
}

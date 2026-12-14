using Aronia;

namespace AroniaSite.Model;

/// <summary>
/// The pages the docs search finds: the docs index, the docs pages and the release notes. Their headings are searched first,
/// then their summaries, then their text (callouts and every front end's variants included).
/// </summary>
public interface IDocsText : IPage;

/// <summary>
/// The front page of the docs, at /docs. Its groups are picked by hand, by topic, the way Django's docs index is; the
/// guides themselves are its children in the tree.
/// </summary>
[Page("docsIndex"), Localized, ChildTypes<DocPage>, Display("Docs index", Description = "The front page of the docs.")]
public sealed partial record DocsIndex : IPage<DocsIndex>, IDocsText
{
    [Title, MaxLength(120), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Searchable(SearchWeight.C), Display("Introduction", Description = "Under the heading, and for search engines and link previews.")]
    public string? Intro { get; init; }

    [MaxItems(12), Display("Groups", Description = "Links to guides, grouped by topic, in order.")]
    public IReadOnlyList<DocGroup> Groups { get; init; } = [];
}

/// <summary>A group of links on the docs index, such as "The content model".</summary>
public sealed record DocGroup
{
    [MaxLength(60), Display("Title")]
    public required string Title { get; init; }

    [MaxLength(200), Display("Text", Description = "A line under the title.")]
    public string? Text { get; init; }

    [MaxItems(12), Display("Guides")]
    public Refs<DocPage> Links { get; init; } = [];
}

/// <summary>
/// A page in the docs. The first level under the docs index is the kind of page (the tutorial, topic guides, how-to
/// guides, reference); the pages under it are the guides, and a guide can have parts under it.
/// </summary>
[Page("docPage"), Localized, ParentTypes<DocsIndex, DocPage>, ChildTypes<DocPage>, Display("Docs page", Description = "A tutorial part, topic guide, how-to guide or reference page.")]
public sealed partial record DocPage : IPage<DocPage>, IDocsText
{
    [Title, MaxLength(120), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Searchable(SearchWeight.B), Display("Summary", Description = "One or two sentences: in lists of guides, search engines and link previews.")]
    public string? Summary { get; init; }

    [Searchable(SearchWeight.C), Display("Text")]
    public RichText<IDocEmbed> Body { get; init; } = RichText<IDocEmbed>.Empty;
}

/// <summary>The page releases are listed on, at /changelog (the site settings point to it).</summary>
[Page("changelogPage"), Localized, LeafPage, Display("Changelog page", Description = "Lists the releases, newest first.")]
public sealed partial record ChangelogPage : IPage<ChangelogPage>
{
    [Title, MaxLength(120), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Display("Introduction")]
    public string? Intro { get; init; }
}

/// <summary>
/// The release notes for one version: what's new, what changed and how to upgrade. Releases are mounted under the
/// changelog page by their slug ("/changelog/0-1-0-preview-1"), not placed in the tree, and listed by date.
/// </summary>
[Page("release"), Localized, Display("Release", Description = "The release notes for one version.")]
public sealed partial record Release : IPage<Release>, IDocsText
{
    public static RoutePattern<Release> Route { get; } = RoutePattern.For<Release>()
        .MountedAt<SiteSettings>(s => s.Changelog)
        .Slug();

    [Title, Invariant, MaxLength(40), Pattern(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$"), Display("Version", Description = "Such as \"0.1.0\" or \"0.1.0-preview.1\".")]
    public required string Version { get; init; }

    [Invariant, Filterable, Sortable, Display("Released on")]
    public required DateOnly ReleasedOn { get; init; }

    [MaxLength(300), MultiLine, Searchable(SearchWeight.B), Display("Summary", Description = "A sentence or two: on the changelog page and in link previews.")]
    public string? Summary { get; init; }

    [Searchable(SearchWeight.C), Display("Notes")]
    public RichText<IDocEmbed> Body { get; init; } = RichText<IDocEmbed>.Empty;
}

/// <summary>What docs and release notes may embed between their paragraphs.</summary>
public interface IDocEmbed : IComponent;

/// <summary>A note set apart from the text: a tip, a warning, or something to know first.</summary>
[Component("callout"), Display("Callout")]
public sealed partial record Callout : IDocEmbed
{
    [Display("Tone")]
    public CalloutTone Tone { get; init; } = CalloutTone.Note;

    [MaxLength(80), Display("Title")]
    public string? Title { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists), Display("Text")]
    public RichText Text { get; init; } = RichText.Empty;
}

/// <summary>
/// Text for some front ends only, such as the Razor version of a step. Readers pick their front end once and every page
/// shows that version; variants next to each other are one set, with tabs for the front ends it covers. Give a set at most
/// one variant per front end, and cover all three unless the text only matters to some.
/// </summary>
[Component("variant"), Display("Front-end variant")]
public sealed partial record Variant : IDocEmbed
{
    [Display("For", Description = "The front ends this text is for.")]
    public FrontEnd For { get; init; } = FrontEnd.Tanstack;

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists | RichTextFeatures.CodeBlock), Display("Text")]
    public RichText Text { get; init; } = RichText.Empty;
}

/// <summary>
/// A screenshot of the admin with numbered pins, which turns into the live admin demo at the same place when clicked. The
/// screenshots and their pins come from the Aronia.Admin.Demo package (admin-demo/shots/shots.json), captured from the
/// admin at Aronia's version, so they never go stale here. The text is a numbered list: item n says what pin n shows.
/// </summary>
[Component("adminShot"), Display("Admin screenshot")]
public sealed partial record AdminShot : IDocEmbed
{
    [MaxLength(40), Pattern(@"^[a-z][a-z-]*$"), Display("Screenshot", Description = "Its name in the demo package, such as \"media\" or \"review\".")]
    public required string Shot { get; init; }

    [MaxLength(200), Pattern(@"^[A-Za-z]+( [A-Za-z]+)*$"), Display("Pins", Description = "The pins to number, in order, by their names in the package, separated by spaces.")]
    public string? Pins { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists), Display("Text", Description = "Under the picture: a numbered list, item n for pin n.")]
    public RichText Text { get; init; } = RichText.Empty;
}

/// <summary>The front ends the docs are written for, in the order the template offers them, named as its --frontend option is.</summary>
public enum FrontEnd
{
    [Display("TanStack Start")]
    Tanstack,

    [Display("Astro")]
    Astro,

    [Display("Razor")]
    Razor,

    [Display("TanStack Start and Astro")]
    Headless,
}

/// <summary>How a callout looks.</summary>
public enum CalloutTone
{
    [Display("Note")]
    Note,

    [Display("Tip")]
    Tip,

    [Display("Warning")]
    Warning,
}

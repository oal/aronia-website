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
[Page("docsIndex"), Localized, ChildTypes<DocPage, ComparisonsIndex>, Display("Docs index", Description = "The front page of the docs.")]
public sealed partial record DocsIndex : IPage<DocsIndex>, IDocsText
{
    [Title, MaxLength(120), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Searchable(SearchWeight.C), Display("Introduction", Description = "Under the heading, and for search engines and link previews.")]
    public string? Intro { get; init; }

    [Searchable(SearchWeight.C), Display("Quickstart", Description = "The shortest way to a running site. When filled in, it is the first topic, open when the page is.")]
    public RichText<IDocEmbed> Quickstart { get; init; } = RichText<IDocEmbed>.Empty;

    [MaxItems(2), Display("Quickstart screenshots", Description = "What the reader gets, under the quickstart, side by side.")]
    public IReadOnlyList<SiteShot> QuickstartShots { get; init; } = [];

    [MaxItems(12), Display("Groups", Description = "Links to guides, grouped by topic, in order.")]
    public IReadOnlyList<DocGroup> Groups { get; init; } = [];
}

/// <summary>A screenshot of a site made with Aronia, shown in a browser window.</summary>
public sealed record SiteShot
{
    [Display("Picture", Description = "16:10, such as a 1200 x 750 window at 1.5 times the size.")]
    public required Asset<Aronia.Assets.Image> Picture { get; init; }

    [MaxLength(60), Display("Address", Description = "In the window's address bar, such as localhost:5180/admin.")]
    public string? Address { get; init; }

    [MaxLength(120), Display("Caption")]
    public string? Caption { get; init; }
}

/// <summary>A group of links on the docs index, such as "The content model".</summary>
public sealed record DocGroup
{
    [MaxLength(60), Display("Title")]
    public required string Title { get; init; }

    [MaxLength(200), Display("Text", Description = "A line under the title.")]
    public string? Text { get; init; }

    [MaxItems(12), Display("Guides")]
    public Refs<IPage> Links { get; init; } = [];
}

/// <summary>
/// A page in the docs. The first level under the docs index is the kind of page (the tutorial, topic guides, how-to
/// guides, reference); the pages under it are the guides, and a guide can have parts under it.
/// </summary>
[Page("docPage"), Localized, ParentTypes<DocsIndex, DocPage>, ChildTypes<DocPage, ComparisonPage>, Display("Docs page", Description = "A tutorial part, topic guide, how-to guide, reference page, comparison hub, or comparison page.")]
public sealed partial record DocPage : IPage<DocPage>, IDocsText
{
    [Title, MaxLength(120), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Searchable(SearchWeight.B), Display("Summary", Description = "One or two sentences: in lists of guides, search engines and link previews.")]
    public string? Summary { get; init; }

    // Without stega marks: the navigation groups guides by comparing it, and a mark differs from page to page.
    [Stega(false), MaxLength(60), Display("Group", Description = "Optional subgroup heading in the docs navigation, such as \"Content\" or \"Deploy and operate\".")]
    public string? Group { get; init; }

    // Not searchable: it repeats what the text says, and a match here would link to the page instead of the section that says it.
    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists), Display("At a glance", Description = "Optional: a sentence or two and up to five bullets with what a new reader most needs to know, in a box above the text. Left empty, the page has no box.")]
    public RichText AtAGlance { get; init; } = RichText.Empty;

    [Searchable(SearchWeight.C), Display("Text")]
    public RichText<IDocEmbed> Body { get; init; } = RichText<IDocEmbed>.Empty;
}

/// <summary>
/// The page releases are listed on, at /release-notes (the site settings point to it). Its type keeps the key it had when
/// the section was called the changelog.
/// </summary>
[Page("changelogPage"), Localized, LeafPage, Display("Release notes page", Description = "Lists the releases, newest first.")]
public sealed partial record ChangelogPage : IPage<ChangelogPage>
{
    [Title, MaxLength(120), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Display("Introduction")]
    public string? Intro { get; init; }
}

/// <summary>
/// The release notes for one version: a headline, up to three highlights shown as copy beside code, then the notes (how to
/// upgrade, breaking changes, what else is new, fixes), each section of which has its heading beside it. Releases are
/// mounted under the release notes page by their slug ("/release-notes/0-1-0-preview-1"), not placed in the tree, and
/// listed by date.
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

    [MaxLength(120), Searchable(SearchWeight.B), Display("Headline", Description = "What the release brings, in plain words: the page's heading, under the version.")]
    public string? Headline { get; init; }

    [MaxLength(300), MultiLine, Searchable(SearchWeight.B), Display("Summary", Description = "A sentence or two: under the headline, on the release notes page and in link previews.")]
    public string? Summary { get; init; }

    // Fields in a list of objects can't be searchable, so the search finds a release's highlights by its headline and summary:
    // name the highlights there.
    [MaxItems(3), Display("Highlights", Description = "The features most readers care about, each told beside its code. The notes don't repeat them, so name them in the headline or summary, which the search reads.")]
    public IReadOnlyList<Highlight> Highlights { get; init; } = [];

    [Searchable(SearchWeight.C), Display("Notes", Description = "Each top-level heading (Upgrade, Breaking changes, Also new, Fixed) sits beside its section.")]
    public RichText<IDocEmbed> Body { get; init; } = RichText<IDocEmbed>.Empty;
}

/// <summary>A feature a release leads with: what it lets you do, beside the code that does it.</summary>
public sealed record Highlight
{
    [MaxLength(30), Display("Area", Description = "A short tag above the title, such as Razor or Admin.")]
    public string? Area { get; init; }

    [MaxLength(80), Display("Title")]
    public required string Title { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists), Display("Text", Description = "Why it matters and how it works, briefly.")]
    public RichText Text { get; init; } = RichText.Empty;

    [MaxLength(40), Pattern(@"^[a-z][a-z-]*$"), Display("Screenshot", Description = "A screenshot from the Aronia.Admin.Demo package, shown in the code column in place of code, such as \"compare\".")]
    public string? Shot { get; init; }

    [MaxItems(3), Display("Code", Description = "One tab each.")]
    public IReadOnlyList<CodeSample> Samples { get; init; } = [];

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Result", Description = "Optional: a line under the code on what it gives you, such as the URL it answers.")]
    public RichText Result { get; init; } = RichText.Empty;

    [Display("Read more", Description = "Where to read more, such as the guide on it.")]
    public Link? Link { get; init; }

    [MaxLength(80), Display("Read more text", Description = "Such as \"Page endpoints in Front ends\".")]
    public string? LinkLabel { get; init; }
}

/// <summary>A piece of code shown in a highlight's code window, under its file name.</summary>
public sealed record CodeSample
{
    [MaxLength(60), Display("File", Description = "The file name on its tab, such as Program.cs, or a short label.")]
    public required string File { get; init; }

    [MaxLength(20), Display("Language", Description = "For highlighting: csharp, razor, typescript, yaml, sh, json, diff.")]
    public string? Language { get; init; }

    [MaxLength(4000), MultiLine, Display("Code")]
    public required string Code { get; init; }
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

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists), Searchable(SearchWeight.C), Display("Text")]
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

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists | RichTextFeatures.CodeBlock), Searchable(SearchWeight.C), Display("Text")]
    public RichText Text { get; init; } = RichText.Empty;
}

/// <summary>
/// A screenshot of the admin with numbered pins, which expands over the page when clicked. The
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

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists), Searchable(SearchWeight.C), Display("Text", Description = "Under the picture: a numbered list, item n for pin n.")]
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

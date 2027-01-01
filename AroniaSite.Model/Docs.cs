using Aronia;

namespace AroniaSite.Model;

/// <summary>
/// The pages the docs search finds: the docs index, the docs pages and the release notes. Their headings are searched first,
/// then their summaries, then their text (callouts and every front end's variants included).
/// </summary>
public interface IDocsText : IPage;

/// <summary>
/// The front page of the docs, at /docs. Its groups gather the guides of every kind by subject, the way Django's docs index
/// does; the guides themselves are its children in the tree.
/// </summary>
[Page("docsIndex"), Localized, ChildTypes<DocPage, ComparisonsIndex, DocTagsPage>, Display("Docs index", Description = "The front page of the docs.")]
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

    [MaxItems(14), Display("Groups", Description = "The topics on the page, in order.")]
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

/// <summary>
/// A topic on the docs index, such as "Content model": every guide of a subject, whatever its kind, or the pages picked here.
/// </summary>
public sealed record DocGroup
{
    [MaxLength(60), Display("Title")]
    public required string Title { get; init; }

    [MaxLength(200), Display("Text", Description = "A line under the title.")]
    public string? Text { get; init; }

    [Display("Subject", Description = "Lists every docs page of this subject, by kind. Leave it empty to pick the guides below.")]
    public DocSubject? Subject { get; init; }

    [MaxItems(12), Display("Guides", Description = "For a topic without a subject. One page alone is followed by the pages under it.")]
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

    [Invariant, Filterable, Display("Subject", Description = "What the page is about. The navigation, the lists of a kind's pages and the docs' front page group by it. Leave it empty for a kind's own page, a tutorial part, a page of the editor guide or a part of another page.")]
    public DocSubject? Subject { get; init; }

    [Invariant, Filterable, MaxItems(4), Display("Tags", Description = "What the page also covers that its subject doesn't say, such as SQLite or caching.")]
    public Refs<DocTag> Tags { get; init; } = [];

    /// <summary>What the navigation grouped by before <see cref="Subject"/>, as free text.</summary>
    [Retired, Stega(false), MaxLength(60), Display("Group")]
    public string? Group { get; init; }

    // Not searchable: it repeats what the text says, and a match here would link to the page instead of the section that says it.
    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists), Display("At a glance", Description = "Optional: a sentence or two and up to five bullets with what a new reader most needs to know, in a box above the text. Left empty, the page has no box.")]
    public RichText AtAGlance { get; init; } = RichText.Empty;

    [Searchable(SearchWeight.C), Display("Text")]
    public RichText<IDocEmbed> Body { get; init; } = RichText<IDocEmbed>.Empty;
}

/// <summary>
/// What a docs page is about. Every kind of page (how-to guides, topic guides, reference) is grouped by the same subjects, in
/// this order.
/// </summary>
public enum DocSubject
{
    [Display("Content model")]
    ContentModel,

    [Display("Changesets and plans")]
    ChangesetsAndPlans,

    [Display("Front ends")]
    FrontEnds,

    [Display("Site features")]
    SiteFeatures,

    [Display("APIs")]
    Apis,

    [Display("Tools and agents")]
    ToolsAndAgents,

    [Display("Events and jobs")]
    EventsAndJobs,

    [Display("Access and security")]
    AccessAndSecurity,

    [Display("Develop and test")]
    DevelopAndTest,

    [Display("Deploy and operate")]
    DeployAndOperate,
}

/// <summary>The page that lists the docs' tags, at /docs/tags. The site settings point to it: the tags are mounted under it.</summary>
[Page("docTagsPage"), Localized, LeafPage, ParentTypes<DocsIndex>, Display("Docs tags page", Description = "Lists the docs' tags.")]
public sealed partial record DocTagsPage : IPage<DocTagsPage>
{
    [Title, MaxLength(120), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Display("Introduction")]
    public string? Intro { get; init; }
}

/// <summary>
/// Something docs pages of several subjects cover, such as SQLite or caching. Its page lists them by kind. The tags are a fixed
/// set: seed/docs/AGENTS.md says when to add one.
/// </summary>
[Page("docTag"), Localized, Display("Docs tag", Description = "Something docs pages of several subjects cover, such as SQLite.")]
public sealed partial record DocTag : IPage<DocTag>
{
    public static RoutePattern<DocTag> Route { get; } = RoutePattern.For<DocTag>()
        .MountedAt<SiteSettings>(s => s.DocTags)
        .Slug();

    [Title, MaxLength(40), Display("Name")]
    public required string Name { get; init; }

    [MaxLength(200), Display("Text", Description = "What the pages with this tag have in common, in a sentence.")]
    public string? Text { get; init; }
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
/// The release notes for one version: a headline and the notes (how to upgrade, breaking changes, what is new, fixes). Each
/// new thing starts with a <see cref="Change"/> that says who it is for, and the page sets them by reader. Releases are mounted
/// under the release notes page by their slug ("/release-notes/0-1-0-preview-1"), not placed in the tree, and listed by date.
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

    [MaxLength(300), MultiLine, Searchable(SearchWeight.B), Display("Summary", Description = "A sentence or two, for search engines, link previews and the docs search. The page itself doesn't show it.")]
    public string? Summary { get; init; }

    [MaxLength(160), Display("Before upgrading", Description = "Optional: what to do before anything else, such as stopping older hosts. Shown under the headline.")]
    public string? UpgradeNote { get; init; }

    /// <summary>What the page led with before the notes said who each change is for. Nothing shows it any more.</summary>
    [Retired, MaxItems(3), Display("Highlights")]
    public IReadOnlyList<Highlight> Highlights { get; init; } = [];

    [Searchable(SearchWeight.C), Display("Notes", Description = "Under Upgrade, Breaking changes, New and Fixed. Each heading under New starts with a Change, which says who it is for.")]
    public RichText<IDocEmbed> Body { get; init; } = RichText<IDocEmbed>.Empty;

    /// <summary>What is new for editors, each as its anchor on the page, a space and its title: what the list of releases shows.</summary>
    [Computed]
    public IReadOnlyList<string> NewForEditors => Listed("editors");

    /// <summary>What is new for developers, as <see cref="NewForEditors"/>.</summary>
    [Computed]
    public IReadOnlyList<string> NewForDevelopers => Listed("developers");

    /// <summary>What is new for those who run the site, as <see cref="NewForEditors"/>.</summary>
    [Computed]
    public IReadOnlyList<string> NewForOperations => Listed("operations");

    [Computed]
    public int BreakingChanges => ReleaseNotes.Read(Body.ToJson()).Breaking.Count;

    private IReadOnlyList<string> Listed(string reader) =>
        [.. ReleaseNotes.Read(Body.ToJson()).For(reader).Select(item => $"{item.Heading.Id} {item.Heading.Text}")];
}

/// <summary>A feature a release led with. Retired: see <see cref="Release.Highlights"/>.</summary>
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

/// <summary>A piece of code shown in a code window, under its file name.</summary>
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

/// <summary>
/// The start of a new thing in a release's notes, right under its heading: who it is for, and a picture of the admin or the
/// code to show large beside it. One with neither is a line that opens.
/// </summary>
[Component("change"), Display("Change")]
public sealed partial record Change : IDocEmbed
{
    [Display("For", Description = "The people it is listed under.")]
    public ChangeReader For { get; init; } = ChangeReader.Developers;

    [Display("Picture", Description = "The admin as this release has it: scripts/release-picture.py takes one from its demo package.")]
    public Asset<Aronia.Assets.Image>? Picture { get; init; }

    [Display("Picture before", Description = "Optional: the same view in the release before. Readers switch between the two.")]
    public Asset<Aronia.Assets.Image>? Earlier { get; init; }

    [MaxLength(120), Display("Caption")]
    public string? Caption { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists | RichTextFeatures.CodeBlock), Searchable(SearchWeight.C), Display("Code", Description = "Code blocks, each under a line with its file name as code. Text after the last one is set under the window.")]
    public RichText Text { get; init; } = RichText.Empty;
}

/// <summary>The people a change in a release can be for.</summary>
public enum ChangeReader
{
    [Display("Editors")]
    Editors,

    [Display("Developers")]
    Developers,

    [Display("Operations")]
    Operations,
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

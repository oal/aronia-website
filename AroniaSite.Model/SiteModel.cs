using Aronia;

namespace AroniaSite.Model;

/// <summary>The content model of the Aronia website. The source generator implements it and writes aronia.schema.json.</summary>
[ImagePreset("shot", Width = 1200, Fit = ImageFit.Inside)]
[ImagePreset("blogCover", Width = 1280, Height = 800, Fit = ImageFit.Cover)]
[ImagePreset("blogInline", Width = 1200, Fit = ImageFit.Inside)]
[ImagePreset("avatar", Width = 160, Height = 160, Fit = ImageFit.Cover)]
public sealed partial class SiteModel : IContentModel;

/// <summary>The site. Add locales here (<c>[Site("main", "en", "nb")]</c>) and routes follow.</summary>
[Site("main", "en")]
public sealed partial class MainSite : ISite;

/// <summary>
/// A page in the site's tree: the front page at "/", and pages under it. A page is a heading, an optional text and a
/// list of sections, so the front page and a plain page are the same type.
/// </summary>
[Page("page"), Localized, Display("Page", Description = "A page in the site's tree, such as the front page.")]
public sealed partial record Page : IPage<Page>
{
    [Title, MaxLength(120), Display("Heading", Description = "The page's name in the admin, menus and the browser tab.")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Display("Summary", Description = "A sentence or two for search engines and link previews.")]
    public string? Summary { get; init; }

    [Display("Text", Description = "Shown under the heading on plain pages.")]
    public RichText Body { get; init; } = RichText.Empty;

    [Display("Sections", Description = "The page's sections, in order.")]
    public Components<ISection> Sections { get; init; } = [];
}

/// <summary>The site's settings: one per site.</summary>
[Entry("siteSettings"), Singleton, Localized, Display("Site settings")]
public sealed partial record SiteSettings : IEntry
{
    [Display("Header button", Description = "The button at the end of the main menu.")]
    public CallToAction? HeaderAction { get; init; }

    [RichText(Allow = RichTextFeatures.Basic), Display("Footer note", Description = "The line beside the logo in the footer.")]
    public RichText FooterNote { get; init; } = RichText.Empty;

    [Display("Release notes page", Description = "Where releases are listed: each release's URL starts with this page's.")]
    public Ref<ChangelogPage>? Changelog { get; init; }

    [Display("Docs tags page", Description = "Where the docs' tags are listed: each tag's URL starts with this page's.")]
    public Ref<DocTagsPage>? DocTags { get; init; }
}

/// <summary>
/// The front page's videos and their silent previews. An entry of its own, outside the seed, because the files are too large for
/// git: <c>scripts/front-videos.sh</c> uploads them.
/// </summary>
[Entry("frontVideos"), Singleton, Display("Front-page videos", Description = "The video files the front page plays.")]
public sealed partial record FrontVideos : IEntry
{
    [Display("For editors")]
    public Asset<Aronia.Assets.Video>? Editors { get; init; }

    [Display("For editors, silent preview", Description = "A short loop without sound, shown before Play.")]
    public Asset<Aronia.Assets.Video>? EditorsPreview { get; init; }

    [Display("For developers")]
    public Asset<Aronia.Assets.Video>? Developers { get; init; }

    [Display("For developers, silent preview", Description = "A short loop without sound, shown before Play.")]
    public Asset<Aronia.Assets.Video>? DevelopersPreview { get; init; }
}

/// <summary>A labelled link, shown as a button.</summary>
public sealed record CallToAction
{
    [MaxLength(40), Display("Label")]
    public required string Label { get; init; }

    [Display("Link to")]
    public required Link Target { get; init; }
}

/// <summary>The components a page's sections may hold.</summary>
public interface ISection : IComponent;

/// <summary>The opening of a page: a headline in two parts, a line of text, up to two buttons, a note and optionally a demo beside them.</summary>
[Component("hero"), Display("Hero")]
public sealed partial record Hero : ISection
{
    [Title, MaxLength(60), Display("Headline")]
    public required string Headline { get; init; }

    [MaxLength(60), Display("Headline, second line", Description = "Shown on its own line in the accent colour.")]
    public string? HeadlineAccent { get; init; }

    [MaxLength(400), MultiLine, Display("Text")]
    public string? Text { get; init; }

    [Display("Main button")]
    public CallToAction? PrimaryAction { get; init; }

    [Display("Second button")]
    public CallToAction? SecondaryAction { get; init; }

    [MaxLength(160), Display("Note", Description = "A short line under the buttons.")]
    public string? Note { get; init; }

    [Display("Demo", Description = "A product demo beside the text. The demo is part of the front end.")]
    public HeroDemo? Demo { get; init; }
}

/// <summary>The demos a hero can show beside its text.</summary>
public enum HeroDemo
{
    [Display("An agent's request and the changeset it made")]
    AgentRequest,
}

/// <summary>"I am [an editor | a developer | an agent]": a picker over one paragraph and one product demo per role.</summary>
[Component("roleSwitcher"), Display("Role switcher")]
public sealed partial record RoleSwitcher : ISection
{
    [Title, MaxLength(80), Display("Heading", Description = "Read by screen readers; the picker sentence is what people see.")]
    public required string Heading { get; init; }

    [MaxLength(40), Display("Anchor", Description = "Lets links point here, such as \"product\" for #product.")]
    public string? Anchor { get; init; }

    [MaxLength(20), Display("Lead", Description = "The words before the picker.")]
    public string Lead { get; init; } = "I am";

    [MaxItems(3), Display("Roles", Description = "One per role, in the picker's order.")]
    public IReadOnlyList<RoleCopy> Roles { get; init; } = [];

    [MaxLength(80), Display("Note under the demo")]
    public string? Note { get; init; }
}

/// <summary>What one role reads beside the picker. The demo for the role is part of the front end.</summary>
public sealed record RoleCopy
{
    [Display("Role")]
    public required Role Role { get; init; }

    [MaxLength(30), Display("In the picker", Description = "Completes the sentence, such as \"an editor\".")]
    public required string Label { get; init; }

    [MaxLength(80), Display("Lead", Description = "The paragraph's first sentence, in bold.")]
    public required string Lead { get; init; }

    [MaxLength(400), MultiLine, Display("Text")]
    public required string Text { get; init; }
}

/// <summary>The roles the front end has a demo for.</summary>
public enum Role
{
    [Display("Editor")]
    Editor,

    [Display("Developer")]
    Developer,

    [Display("Agent")]
    Agent,
}

/// <summary>A heading and a line of text beside a few numbered points.</summary>
[Component("steps"), Display("Steps")]
public sealed partial record Steps : ISection
{
    [Title, MaxLength(80), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(40), Display("Anchor", Description = "Lets links point here, such as \"rules\" for #rules.")]
    public string? Anchor { get; init; }

    [MaxLength(300), MultiLine, Display("Text", Description = "Shown under the heading.")]
    public string? Text { get; init; }

    [MaxItems(6), Display("Steps")]
    public IReadOnlyList<Step> Items { get; init; } = [];
}

/// <summary>One step.</summary>
public sealed record Step
{
    [MaxLength(40), Display("Title")]
    public required string Title { get; init; }

    [MaxLength(200), MultiLine, Display("Text")]
    public required string Text { get; init; }
}

/// <summary>Measured numbers with what they measure, and where they come from.</summary>
[Component("figures"), Display("Figures")]
public sealed partial record Figures : ISection
{
    [Title, MaxLength(80), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(40), Display("Anchor", Description = "Lets links point here, such as \"numbers\" for #numbers.")]
    public string? Anchor { get; init; }

    [MaxItems(4), Display("Figures")]
    public IReadOnlyList<Figure> Items { get; init; } = [];

    [RichText(Allow = RichTextFeatures.Basic), Display("Source", Description = "How and where they were measured.")]
    public RichText Source { get; init; } = RichText.Empty;
}

/// <summary>One measured number.</summary>
public sealed record Figure
{
    [MaxLength(12), Display("Value", Description = "As shown, such as \"1.98\".")]
    public required string Value { get; init; }

    [MaxLength(6), Display("Unit", Description = "Such as \"ms\".")]
    public string? Unit { get; init; }

    [MaxLength(120), Display("What it measures")]
    public required string Label { get; init; }
}

/// <summary>What one kind of reader waits for, or what the server needs, measured for every release. The numbers and the charts are part of the front end.</summary>
[Component("benchmarks"), Display("Benchmarks", Description = "Measurements of every release: what visitors, editors or developers wait for, or the memory the server needs.")]
public sealed partial record Benchmarks : ISection
{
    [Title, MaxLength(80), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(40), Display("Anchor", Description = "Lets links point here, such as \"memory\" for #memory.")]
    public string? Anchor { get; init; }

    [Display("Shows")]
    public required BenchmarkView Shows { get; init; }

    [MaxLength(400), MultiLine, Display("Text", Description = "{openArticle} becomes the latest release's number, and {openArticle:preview.9} that release's, for the storage the page shows.")]
    public string? Text { get; init; }

    [MaxItems(24), Display("Notes on the charts", Description = "Why a number changed, written on its chart at the release that changed it.")]
    public IReadOnlyList<BenchmarkNote> Changes { get; init; } = [];

    [RichText(Allow = RichTextFeatures.Basic), Display("Note", Description = "Shown under the chart, such as how it was measured.")]
    public RichText Note { get; init; } = RichText.Empty;
}

/// <summary>Who waits for the measured work, which also decides the section's ground. The front end has the benchmarks of each.</summary>
public enum BenchmarkView
{
    [RenamedFrom("tasks"), Display("What visitors wait for")]
    Visitors,

    [Display("What editors wait for")]
    Editors,

    [RenamedFrom("releases"), Display("What developers wait for")]
    Developers,

    [RenamedFrom("memory"), Display("The memory the server needs")]
    Server,
}

/// <summary>Why a number changed in a release.</summary>
public sealed record BenchmarkNote
{
    [Display("Benchmark")]
    public required BenchmarkMeasure Measure { get; init; }

    [MaxLength(20), Display("Release", Description = "As the page shows it, such as \"preview.19\".")]
    public required string Release { get; init; }

    [MaxLength(90), Display("What changed", Description = "Short: it stands on the chart.")]
    public required string Text { get; init; }

    [Display("Storage", Description = "Empty when it holds for both.")]
    public BenchmarkStorageKind? Storage { get; init; }
}

/// <summary>The storages the releases are measured on.</summary>
public enum BenchmarkStorageKind
{
    [Display("Postgres")]
    Postgres,

    [Display("SQLite")]
    Sqlite,
}

/// <summary>The benchmarks the front end shows (AroniaSite.Cms/Performance/Measures.cs).</summary>
public enum BenchmarkMeasure
{
    [Display("Open an article")]
    OpenArticle,

    [Display("Open a cached article")]
    CachedArticle,

    [Display("Pages per second")]
    PagesPerSecond,

    [Display("First page after a start")]
    FirstPage,

    [Display("Search with snippets")]
    SearchSnippets,

    [Display("Search as you type")]
    SearchAsYouType,

    [Display("Resize a 12 MP photo")]
    ResizePhoto,

    [Display("Publish 50 pages")]
    PublishMany,

    [Display("Open the content list")]
    ContentList,

    [Display("Open an article to edit")]
    OpenEditor,

    [Display("Autosave an edit")]
    Autosave,

    [Display("Publish a page")]
    Publish,

    [Display("Search in the admin")]
    AdminSearch,

    [Display("Check a content plan")]
    CheckPlan,

    [Display("First seed")]
    FirstSeed,

    [Display("Export the site")]
    Export,

    [Display("Start the host")]
    Start,

    [Display("Resolve a page")]
    ResolvePage,

    [Display("Peak memory")]
    PeakMemory,
}

/// <summary>Two features side by side, each on the ground of the reader it is for, over a picture of it.</summary>
[Component("featureHalves"), Display("Feature halves", Description = "Two features side by side, each with a picture.")]
public sealed partial record FeatureHalves : ISection
{
    [MaxItems(2), Display("Halves", Description = "One for editors and one for developers.")]
    public IReadOnlyList<FeatureHalf> Halves { get; init; } = [];
}

/// <summary>One feature shown large: a heading, a text, a link and a picture.</summary>
public sealed record FeatureHalf
{
    [Display("Audience", Description = "Picks the colour.")]
    public required VideoAudience Audience { get; init; }

    [MaxLength(80), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Display("Text")]
    public required string Text { get; init; }

    [Display("Link", Description = "Shown at the end of the text.")]
    public CallToAction? Action { get; init; }

    [MaxLength(40), Pattern(@"^[a-z][a-z-]*$"), Display("Admin screenshot", Description = "Its name in the demo package, such as \"statistics\". It follows Aronia's version. Used when there is no picture.")]
    public string? Shot { get; init; }

    [Display("Picture", Description = "16:10, for what isn't in the admin.")]
    public Asset<Aronia.Assets.Image>? Picture { get; init; }
}

/// <summary>Features in a few named groups.</summary>
[Component("featureGroups"), Display("Feature groups")]
public sealed partial record FeatureGroups : ISection
{
    [Title, MaxLength(80), Display("Heading")]
    public required string Heading { get; init; }

    [MaxItems(4), Display("Groups")]
    public IReadOnlyList<FeatureGroup> Groups { get; init; } = [];
}

/// <summary>A named group of features.</summary>
public sealed record FeatureGroup
{
    [MaxLength(40), Display("Title")]
    public required string Title { get; init; }

    [MaxItems(8), Display("Features")]
    public IReadOnlyList<Feature> Features { get; init; } = [];
}

/// <summary>One feature: a name and a line about it, and optionally where to read more.</summary>
public sealed record Feature
{
    [MaxLength(40), Display("Name")]
    public required string Name { get; init; }

    [MaxLength(160), Display("Text")]
    public required string Text { get; init; }

    [Display("Link to", Description = "Where to read more, such as the guide on it. The name becomes the link.")]
    public Link? Target { get; init; }
}

/// <summary>How to start: a heading, a line, the commands to run, a status line and buttons.</summary>
[Component("getStarted"), Display("Get started")]
public sealed partial record GetStarted : ISection
{
    [Title, MaxLength(80), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(40), Display("Anchor", Description = "Lets links point here, such as \"start\" for #start.")]
    public string? Anchor { get; init; }

    [MaxLength(400), MultiLine, Display("Text")]
    public string? Text { get; init; }

    [MaxItems(8), Display("Commands", Description = "Shell commands, one per line, in order.")]
    public IReadOnlyList<Command> Commands { get; init; } = [];

    [MaxLength(160), Display("Status", Description = "A line under the commands, such as the release's status and licence.")]
    public string? Status { get; init; }

    [Display("Main button")]
    public CallToAction? PrimaryAction { get; init; }

    [Display("Second button")]
    public CallToAction? SecondaryAction { get; init; }
}

/// <summary>One shell command.</summary>
public sealed record Command
{
    [MaxLength(120), Display("Command")]
    public required string Text { get; init; }
}

/// <summary>
/// The opening of the front page: a headline over two videos, one for editors and one for developers.
/// </summary>
[Component("videoHero"), Display("Video hero", Description = "A headline over two videos.")]
public sealed partial record VideoHero : ISection
{
    [Title, MaxLength(80), Display("Headline")]
    public required string Headline { get; init; }

    [MaxItems(2), Display("Videos", Description = "One per audience, side by side.")]
    public IReadOnlyList<HeroVideo> Videos { get; init; } = [];
}

/// <summary>One of the front page's videos. The files are in <see cref="FrontVideos"/>, and the still is part of the front end.</summary>
public sealed record HeroVideo
{
    [Display("Audience", Description = "Picks the colour, the still and the files in Front-page videos.")]
    public required VideoAudience Audience { get; init; }

    [MaxLength(40), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(160), MultiLine, Display("Text")]
    public required string Text { get; init; }

    [MaxLength(20), Display("YouTube id", Description = "The last part of the video's address, such as \"K65QDyfSUDE\". Play leads there while Front-page videos has no file.")]
    public required string YouTubeId { get; init; }

    [MaxLength(6), Display("Length", Description = "As shown on the button, such as \"1:31\".")]
    public required string Length { get; init; }
}

/// <summary>Who a part of the front page is for.</summary>
public enum VideoAudience
{
    [Display("Editors")]
    Editors,

    [Display("Developers")]
    Developers,
}

/// <summary>How fast the latest release opens a page, as a large heading. The numbers come from the releases' measurements.</summary>
[Component("speed"), Display("Speed", Description = "One measured number as a large heading, filled in from the latest release's measurements.")]
public sealed partial record Speed : ISection
{
    [Title, MaxLength(100), Display("Heading", Description = "{time} becomes the time to open an article, such as \"14 ms\".")]
    public required string Heading { get; init; }

    [MaxLength(40), Display("Anchor", Description = "Lets links point here, such as \"speed\" for #speed.")]
    public string? Anchor { get; init; }

    [MaxLength(300), MultiLine, Display("Text", Description = "How it was measured. {release} becomes the release, {time} the time, and {cached} the time from the page cache.")]
    public string? Text { get; init; }

    [Display("Link")]
    public CallToAction? Action { get; init; }
}

/// <summary>A heading and a line of text over the live admin demo, driven by a list of jobs.</summary>
[Component("adminTour"), Display("Admin tour", Description = "The live admin demo, with a list of jobs that each open a part of it.")]
public sealed partial record AdminTour : ISection
{
    [Title, MaxLength(80), Display("Headline")]
    public required string Headline { get; init; }

    [MaxLength(300), MultiLine, Display("Text")]
    public string? Text { get; init; }

    [Display("Main button")]
    public CallToAction? PrimaryAction { get; init; }

    [Display("Second button")]
    public CallToAction? SecondaryAction { get; init; }

    [MaxItems(9), Display("Jobs", Description = "In order. The first is open when the page loads.")]
    public IReadOnlyList<TourJob> Jobs { get; init; } = [];

    [MaxLength(120), Display("Note under the demo")]
    public string? Note { get; init; }
}

/// <summary>One job in the tour: what people do there, and the part of the demo that shows it.</summary>
public sealed record TourJob
{
    [Display("Part of the demo")]
    public required AdminScene Scene { get; init; }

    [MaxLength(40), Display("Name", Description = "What someone does there, such as \"Review a change\".")]
    public required string Name { get; init; }

    [MaxLength(200), MultiLine, Display("Text")]
    public required string Text { get; init; }

    [Display("Link to", Description = "Where to read more.")]
    public Link? Target { get; init; }
}

/// <summary>The parts of the demo a tour job can open at: the scenes of the Aronia.Admin.Demo package (<c>?scene=</c>) with a screenshot. The agent demo is now in the operations section, so the tour leaves out a job with <c>Agent</c>.</summary>
public enum AdminScene
{
    [Display("Home")]
    Home,

    [Display("Entry editor")]
    Editor,

    [Display("Write mode")]
    Write,

    [Display("Agent (not shown: the operations section has it)")]
    Agent,

    [Display("Changeset in review")]
    Review,

    [Display("Changesets")]
    Changesets,

    [Display("Page tree")]
    Tree,

    [Display("Assets")]
    Media,

    [Display("People")]
    People,

    [Display("Webhooks")]
    Webhooks,

    [Display("Jobs")]
    Jobs,

    [Display("Event handlers")]
    Handlers,
}

/// <summary>A content type in C# and what comes from each of its fields: the form, the types, the API and the agent's call. The demo is part of the front end.</summary>
[Component("recordDemo"), Display("Content type demo")]
public sealed partial record RecordDemo : ISection
{
    [Title, MaxLength(80), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(40), Display("Anchor", Description = "Lets links point here, such as \"model\" for #model.")]
    public string? Anchor { get; init; }

    [MaxLength(400), MultiLine, Display("Text")]
    public string? Text { get; init; }

    [Display("Link")]
    public CallToAction? Action { get; init; }

    [MaxLength(80), Display("Rules heading", Description = "Introduces the privacy and access rules a field can carry, below the code sample.")]
    public string? RulesHeading { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Rules text")]
    public RichText RulesText { get; init; } = RichText.Empty;

    [MaxLength(80), Display("Personal data heading")]
    public string? PersonalDataHeading { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Personal data text")]
    public RichText PersonalDataText { get; init; } = RichText.Empty;

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Personal data note")]
    public RichText PersonalDataNote { get; init; } = RichText.Empty;

    [MaxLength(80), Display("Members-only heading")]
    public string? MembersHeading { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Members-only text")]
    public RichText MembersText { get; init; } = RichText.Empty;

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Members-only note")]
    public RichText MembersNote { get; init; } = RichText.Empty;
}

/// <summary>A text beside an agent at work, and under them the same operations from the admin, an agent and the terminal. The agent demo is part of the front end.</summary>
[Component("operations"), Display("Agents and operations")]
public sealed partial record Operations : ISection
{
    [Title, MaxLength(80), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(40), Display("Anchor", Description = "Lets links point here, such as \"agents\" for #agents.")]
    public string? Anchor { get; init; }

    [RichText(Allow = RichTextFeatures.Basic), Display("Text")]
    public RichText Text { get; init; } = RichText.Empty;

    [MaxLength(300), MultiLine, Display("Text over the table")]
    public string? TableText { get; init; }

    [MaxItems(10), Display("Operations")]
    public IReadOnlyList<OperationRow> Items { get; init; } = [];
}

/// <summary>One operation, as each surface names it.</summary>
public sealed record OperationRow
{
    [MaxLength(40), Display("In the admin", Description = "What a person does, such as \"Edit a field\".")]
    public required string Action { get; init; }

    [MaxLength(40), Display("MCP tool", Description = "Such as \"update_entry\".")]
    public required string Tool { get; init; }

    [MaxLength(40), Display("CLI command", Description = "Such as \"aronia set\".")]
    public required string Command { get; init; }
}

/// <summary>A project's options and the commands that create it. The options are the template's, so they are part of the front end.</summary>
[Component("projectBuilder"), Display("Project builder")]
public sealed partial record ProjectBuilder : ISection
{
    [Title, MaxLength(80), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(40), Display("Anchor", Description = "Lets links point here, such as \"start\" for #start.")]
    public string? Anchor { get; init; }

    [MaxLength(300), MultiLine, Display("Text")]
    public string? Text { get; init; }

    [MaxLength(40), Display("CLI and template version", Description = "The Aronia CLI version in the project builder's command and the Aronia.Templates version it installs, such as \"0.1.0-preview.9\".")]
    public required string TemplateVersion { get; init; }

    [MaxLength(160), Display("Status", Description = "A line at the end, such as the release's status and licence.")]
    public string? Status { get; init; }

    [Display("Main button")]
    public CallToAction? PrimaryAction { get; init; }

    [Display("Second button")]
    public CallToAction? SecondaryAction { get; init; }
}

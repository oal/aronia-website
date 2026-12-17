using Aronia;

namespace AroniaSite.Model;

/// <summary>The content model of the Aronia website. The source generator implements it and writes aronia.schema.json.</summary>
[ImagePreset("shot", Width = 1200, Fit = ImageFit.Inside)]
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

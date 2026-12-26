using Aronia;

namespace AroniaSite.Model;

/// <summary>
/// A comparison of Aronia with one other CMS: two identity cards (Aronia and the other CMS, one fact per row), the
/// differences that decide between them, and the detail below them. The hub is a <see cref="DocPage"/> under the docs
/// index; these pages sit under it. Facts are structured fields, not a Markdown table, so the template can pair them
/// by row and the Markdown view can list them without a table.
/// </summary>
[Page("comparisonPage"), Localized, ParentTypes<DocPage, ComparisonsIndex>, Display("Comparison page", Description = "Aronia compared with one other CMS: identity facts, the differences that decide, and the detail.")]
public sealed partial record ComparisonPage : IPage<ComparisonPage>, IDocsText
{
    [Title, MaxLength(120), Display("Heading", Description = "The page's name in the admin, menus and the browser tab.")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Searchable(SearchWeight.B), Display("Summary", Description = "One or two sentences: in lists of guides, search engines and link previews.")]
    public string? Summary { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists), Display("At a glance", Description = "Optional: a sentence or two and up to five bullets with what a new reader most needs to know, in a box above the text. Left empty, the page has no box.")]
    public RichText AtAGlance { get; init; } = RichText.Empty;

    [MaxLength(40), Display("Other CMS", Description = "The CMS this page compares Aronia with, such as \"Strapi\".")]
    public required string OtherCms { get; init; }

    [MaxLength(60), Display("Version checked", Description = "The version of the other CMS the facts were checked against, such as \"v5.68.0\".")]
    public string? OtherVersion { get; init; }

    [MaxLength(40), Display("Status", Description = "The other CMS's status, such as \"Stable\". Aronia's preview status is stated in the text.")]
    public string? OtherStatus { get; init; }

    [Display("Checked on", Description = "The date the facts were checked against primary sources.")]
    public required DateOnly CheckedOn { get; init; }

    [MaxItems(8), Display("Identity facts", Description = "One per row, in the cards' order: the same dimension for Aronia and for the other CMS.")]
    public IReadOnlyList<IdentityFact> Facts { get; init; } = [];

    [MaxItems(6), Display("Differences", Description = "The differences that decide between the two, in order. Each states both sides and what it matters for.")]
    public IReadOnlyList<ComparisonDifference> Differences { get; init; } = [];

    [Searchable(SearchWeight.C), Display("Text", Description = "The detail below the cards and differences: how the other CMS works, editing and review, agents, what they have in common, migration, and the sources checked.")]
    public RichText<IDocEmbed> Body { get; init; } = RichText<IDocEmbed>.Empty;
}

/// <summary>One dimension in the identity cards: a label and one short fact per side.</summary>
public sealed record IdentityFact
{
    [MaxLength(40), Display("Label", Description = "The dimension, such as \"Licence\" or \"Database\".")]
    public required string Label { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Aronia", Description = "The fact for Aronia, short: a lead fact and its condition.")]
    public RichText Aronia { get; init; } = RichText.Empty;

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Other CMS", Description = "The same fact for the other CMS.")]
    public RichText Other { get; init; } = RichText.Empty;
}

/// <summary>One difference that decides: what each side does, and what it matters for.</summary>
public sealed record ComparisonDifference
{
    [MaxLength(80), Display("Title", Description = "The difference, such as \"Approval before publish\".")]
    public required string Title { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Aronia", Description = "How Aronia handles this difference.")]
    public RichText Aronia { get; init; } = RichText.Empty;

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Other CMS", Description = "How the other CMS handles this difference.")]
    public RichText Other { get; init; } = RichText.Empty;

    [RichText(Allow = RichTextFeatures.Basic), Display("Matters if", Description = "What the difference changes for a reader, stated as a condition.")]
    public RichText Matters { get; init; } = RichText.Empty;
}

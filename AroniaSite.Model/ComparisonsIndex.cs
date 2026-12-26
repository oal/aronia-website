using Aronia;

namespace AroniaSite.Model;

/// <summary>
/// The Comparisons hub: an index of the twelve comparison pages, then a full-width capability table ("All twelve
/// at a glance") below them. The pages are <see cref="ComparisonPage"/>s under this hub. The matrix cells are
/// structured fields aligned by index with <see cref="MatrixColumn.Columns"/>, so a cell cannot drift from its
/// column, and the template colours each cell by its state.
/// </summary>
[Page("comparisonsIndex"), Localized, ParentTypes<DocsIndex>, ChildTypes<ComparisonPage>, Display("Comparisons index", Description = "The Comparisons hub: the twelve comparison pages, then a full-width capability table.")]
public sealed partial record ComparisonsIndex : IPage<ComparisonsIndex>, IDocsText
{
    [Title, MaxLength(120), Display("Heading", Description = "The page's name in the admin, menus and the browser tab. The nav's overview link reads \"All\" plus this heading in lower case, so keep it short.")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Searchable(SearchWeight.B), Display("Summary", Description = "One or two sentences: in lists of guides, search engines and link previews.")]
    public string? Summary { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code | RichTextFeatures.Lists), Display("At a glance", Description = "Optional: a sentence or two and up to five bullets with what a new reader most needs to know, in a box above the text. Left empty, the page has no box.")]
    public RichText AtAGlance { get; init; } = RichText.Empty;

    [Searchable(SearchWeight.C), Display("Text", Description = "The introduction above the list of comparison pages: how to read them, and what the checks mean.")]
    public RichText<IDocEmbed> Body { get; init; } = RichText<IDocEmbed>.Empty;

    [MaxItems(13), Display("Matrix columns", Description = "One per CMS in the capability table, in order, Aronia first. Each links to its comparison page, except Aronia.")]
    public IReadOnlyList<MatrixColumn> Columns { get; init; } = [];

    [MaxItems(16), Display("Matrix rows", Description = "One capability per row, with one cell per column, in the same order as the columns. A cell states its kind and, where the kind is qualified, says how.")]
    public IReadOnlyList<MatrixRow> Rows { get; init; } = [];
}

/// <summary>One column of the capability table: a CMS and its comparison page.</summary>
public sealed record MatrixColumn
{
    [MaxLength(40), Display("CMS", Description = "The CMS in the column header, such as \"Strapi\".")]
    public required string Name { get; init; }

    [Display("Comparison page", Description = "The page this column links to. Leave empty for Aronia, the first column.")]
    public Ref<ComparisonPage>? Page { get; init; }
}

/// <summary>One capability row of the capability table, with one cell per column.</summary>
public sealed record MatrixRow
{
    [MaxLength(60), Display("Capability", Description = "The capability in the first column, such as \"Database\" or \"Draft and publish\".")]
    public required string Label { get; init; }

    [MaxItems(13), Display("Cells", Description = "One per column, in the same order as the columns.")]
    public IReadOnlyList<MatrixCell> Cells { get; init; } = [];
}

/// <summary>One cell of the capability table: its kind (yes, part, no, or unknown) and, for a qualified kind, how.</summary>
public sealed record MatrixCell
{
    [MaxLength(16), Display("State", Description = "\"yes\" in core, \"part\" paid, beta, hosted only or plugin, \"no\" not found in the documentation checked, or \"unknown\" not stated in the sources checked.")]
    public required string State { get; init; }

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Text", Description = "What the cell says: the databases, or the qualification (\"Paid\", \"Studio only\"). Empty for a plain yes, no, or unknown.")]
    public RichText Text { get; init; } = RichText.Empty;

    [RichText(Allow = RichTextFeatures.Basic | RichTextFeatures.Code), Display("Note", Description = "Optional: a short popover behind an asterisk, for cells whose qualification alone misleads, such as Aronia's \"Can require\" approval. Empty for most cells.")]
    public RichText Note { get; init; } = RichText.Empty;
}

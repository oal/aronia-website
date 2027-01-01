using Aronia;

namespace AroniaSite.Model;

/// <summary>
/// A person who writes blog posts: reusable across posts so their photo, role and bio live in one place.
/// </summary>
[Entry("author"), Localized, Display("Author", Description = "A person who writes blog posts.")]
public sealed partial record Author : IEntry
{
    [Title, MaxLength(80), Display("Name")]
    public required string Name { get; init; }

    [MaxLength(80), Display("Role", Description = "Optional short line under the name, such as \"Creator of Aronia\".")]
    public string? Role { get; init; }

    [MaxLength(300), MultiLine, Display("Bio", Description = "Optional short bio shown at the end of a post.")]
    public string? Bio { get; init; }

    [Invariant, MaxLength(200), Pattern(@"^https://\S+$"), Stega(false), Display("Web address", Description = "Optional: a page about the author, such as a website or GitHub profile. Their name links to it under a post, and search engines read it.")]
    public string? Url { get; init; }

    [Invariant, Display("Photo", Description = "Portrait shown beside the byline and author bio. Set a focal point on the face for square crops.")]
    public Asset<Aronia.Assets.Image>? Photo { get; init; }
}

/// <summary>
/// The blog's front page, at /blog. Posts live directly under it in the page tree and are listed newest first.
/// </summary>
[Page("blogIndex"), Localized, ChildTypes<BlogPost>, Display("Blog page", Description = "Lists the blog posts, newest first.")]
public sealed partial record BlogIndex : IPage<BlogIndex>
{
    [Title, MaxLength(120), Display("Heading")]
    public required string Heading { get; init; }

    [MaxLength(300), MultiLine, Display("Introduction")]
    public string? Intro { get; init; }
}

/// <summary>
/// A long-form article on the blog. Lives under the blog page in the page tree ("/blog/one-operation-catalog") and is
/// listed by date. Supports an optional cover image and inline images, callouts, diagrams, and admin screenshots in its body.
/// </summary>
[Page("blogPost"), Localized, WriteMode, ParentTypes<BlogIndex>, LeafPage, Display("Blog post", Description = "A long-form article on the blog.")]
public sealed partial record BlogPost : IPage<BlogPost>, IDocsText
{
    [Title, MaxLength(120), Display("Heading")]
    public required string Heading { get; init; }

    [Invariant, Filterable, Sortable, Display("Published on", Group = "Details")]
    public required DateOnly PublishedOn { get; init; }

    [Invariant, Display("Author", Description = "Who wrote the post.", Group = "Details")]
    public Ref<Author>? Author { get; init; }

    [MaxLength(300), MultiLine, Searchable(SearchWeight.B), Display("Summary", Description = "A sentence or two: on the blog page, in search engines, and in link previews.")]
    public string? Summary { get; init; }

    [Display("Cover image", Description = "Optional. Shown in a 16:10 frame on the blog page and at the top of the post.", Group = "Details")]
    public Asset<Aronia.Assets.Image>? Cover { get; init; }

    [MaxLength(200), Display("Cover caption", Description = "Optional caption shown under the cover image on the post page.", Group = "Details")]
    public string? CoverCaption { get; init; }

    [Searchable(SearchWeight.C), Display("Text")]
    public RichText<IDocEmbed> Body { get; init; } = RichText<IDocEmbed>.Empty;
}

/// <summary>An image embedded between paragraphs, framed in the site's container with an optional caption.</summary>
[Component("blogImage"), Display("Image")]
public sealed partial record InlineImage : IDocEmbed
{
    [Display("Picture")]
    public required Asset<Aronia.Assets.Image> Picture { get; init; }

    [MaxLength(200), Display("Caption")]
    public string? Caption { get; init; }
}

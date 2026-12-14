Aronia relies on a small, strict vocabulary: **entry**, **page**, **variant**, **component**, and **reference**. This guide explains each concept, how they fit together, and the design decisions behind them.

## Entries

An **entry** is a content item with one permanent ID. Entries created through the admin UI, [CLI](aronia:$cli), or [Authoring API](aronia:$apis) receive a UUIDv7. Entries created by a [plan](aronia:$plans) receive a deterministic UUIDv5 derived from the plan's namespace and step key, so re-applying the plan always finds the same entry. That ID never changes and remains identical across every environment populated by a plan or sync. Operations accept paths and URLs as shorthand, but references always store the ID, so moving or renaming a page never breaks links pointing to it.

Every entry belongs to a single **content type**, fixed at creation time. Content types are declared as C# records:

```csharp
[Entry("person"), Display("Person")]
public sealed partial record Person : IEntry
{
    [Title, MaxLength(80)]
    public required string Name { get; init; }

    public Asset<Aronia.Assets.Image>? Photo { get; init; }
}
```

`[Title]` marks the text field that names the entry everywhere: `sys.title`, the admin, pickers, search, and sorting by `title`. A type without one is named by its first text field that has a value and that every reader can see, and an asset without a title by its file's name.

Deleting an entry unpublishes it and marks it as deleted in place. Nothing is moved to a separate table, so restoring a deleted entry puts it right back where it belonged.

### Singletons, taxonomies, and plain objects

- **Singletons (`[Singleton]`):** Declare exactly one entry per site (such as `SiteSettings`, which cannot be deleted). Pass `Key` (`[Singleton(Key = "key")]`) for keyed singletons—one entry per site and key value, such as navigation menus. Every model with pages automatically includes the built-in `Menu` (keyed singleton) and `Redirect` types from `Aronia.Navigation`.
- **Taxonomies (`ITerm<T>`):** Implement `ITerm<Tag>` instead of `IEntry` on a tag or category type to gain an optional built-in `parent` reference to another term of the same type for hierarchical taxonomies.
- **Plain objects:** A regular C# record without `[Component]` (such as `SeoMeta` or `CallToAction`) embeds structured, non-polymorphic fields directly inside an entry or component without needing its own type key.

### Sharing fields between types

Content types are plain C# records, so three ordinary C# tools let several types share fields or be treated alike. The manifest still lists every content type with all of its fields, wherever they were declared.

- **An abstract base record** shares fields. A content type takes every field property of its base records, at any depth, with their attributes (`[Title]`, `[MaxLength]`, `[Localized]`, …): the base's fields first, then its own. The base carries no `[Page]`, `[Entry]`, or `[Component]` attribute and is not a content type. Declare each field once in the chain: don't declare a base's field again in a derived record.

  ```csharp
  public abstract record Content : IEntry
  {
      [Title, MaxLength(120)] public required string Heading { get; init; }
      public string? Summary { get; init; }
  }

  [Page("article")]
  public sealed partial record Article : Content, IPage<Article> { /* heading, summary, then its own fields */ }

  [Entry("author")]
  public sealed partial record Author : Content { /* heading, summary, then its own fields */ }
  ```

- **A plain object** groups fields that belong together (`SeoMeta`, an address) into one field that any type can hold, addressed by name (`seo.title`). Prefer it to a base record when the fields read as one thing, or when only some types need them.
- **An interface with properties** treats several types alike. An interface that extends `IEntry` names the allowed targets of a reference (`Refs<ITeaser>` accepts every content type that implements `ITeaser`) and of a typed read in C# (`site.Query<ITeaser>()` lists entries of every such type, each as its own C# type); one that extends `IComponent` names the allowed types of a components field (`Components<ISection>`). The types still declare the fields themselves, or take them from a base record.

  ```csharp
  public interface ITeaser : IEntry
  {
      string Heading { get; }
      string? Summary { get; }
  }

  // Declare the base above as `Content : ITeaser`, and Article and Author both implement it.
  ```

## Pages

A **page** is an entry with a URL route. Page types implement `IPage<T>` and carry the `[Page]` attribute:

- Without a route pattern, a page is a **tree page**: its URL is its parent's path plus its own slug, arranged by editors in the site's page tree.
- With a route pattern, a page belongs to a **collection**, such as blog posts mounted under a blog landing page by year. See [Pages and routes](aronia:$routes).

Use `[ChildTypes<…>]` and `[ParentTypes<…>]` to constrain where page types can live in the tree, and `[LeafPage]` to forbid child pages. Without those attributes, any page type can nest under any other.

## Variants

Every field on a content type is either **localized** (one value per locale) or **invariant** (one shared value across all locales). Adding `[Localized]` to a type makes its fields localized by default, and `[Invariant]` opts individual fields out.

Internally, an entry consists of one **invariant part** and one **variant** for each locale in which it has been written. Each part maintains its own published version, shared draft, and [changeset drafts](aronia:$changesets). Publishing the Norwegian variant of a page never touches the English one, and a translator cannot accidentally publish someone else's unfinished edit.

```sh
dotnet aronia get /about --locale nb      # read the Norwegian variant
dotnet aronia locale add /about nb        # start a new variant
```

An entry is **live** in a locale when its invariant part is published and (if the type has localized fields) its variant in that locale is also published. A variant cannot go live before its invariant part. Aronia checks this at validation time, so a misconfigured scheduled changeset fails when you schedule it rather than at publish time.

Sites define locale fallback chains with `[Fallback]`. If no chain is specified, locales fall back to the site's default locale. Fallback is resolved at read time without duplicating data:

```csharp
[Site("main", "en", "nb", "nb-NO"), Fallback("nb-NO", "nb", "en")]
public sealed partial class MainSite : ISite;
```

- **Referenced entries and listings** fall back automatically: an author, teaser, or site settings record resolves from the first locale in the chain where it is live, and the response reports which locale was served.
- **Pages do not fall back by default.** A page gets a URL in a locale only when it is live there, so untranslated pages return 404 (`FallbackRouting.None`). Set `FallbackRouting.Redirect` to redirect to the fallback locale's URL, or `FallbackRouting.Canonical` to serve fallback content with a canonical link. See [Pages and routes](aronia:$routes).
- **Fields do not fall back by default.** Setting `FieldFallback = true` on the site fills empty optional localized fields on a live variant from the fallback locale.

Because listings fall back, a listing in `nb` also includes entries that only exist in `en`, served in `en` (each item's `locale` says which). To keep only entries with content in the requested locale, filter on it: `where[locale]=nb` in the [Query API](aronia:$query-api), or `.Where("locale", "nb")` in a C# query.

## Components

Aronia gives you two ways to compose content: **components**, which are embedded inside an entry, and **references**, which link to separate entries.

A `Component<T>` field holds a single embedded component, and `Components<T>` holds an ordered list. `T` can be a concrete component record or an interface implemented by multiple component types:

```csharp
public interface ISection : IComponent;

[Component("hero")]
public sealed partial record Hero : ISection
{
    [Title, MaxLength(60)]
    public required string Headline { get; init; }

    public CallToAction? PrimaryAction { get; init; }
}
```

Codegen emits a TypeScript discriminated union on `type`, so a front end's `switch` over sections is exhaustively type-checked (see [Front ends](aronia:$front-ends)).

Each component instance carries a stable **key** (a short ID preserved across reorders and versions). Edits, diffs, plans, and preview markers address components by key (`sections[k:hero].headline`) rather than array index, preventing conflicting overwrites when two people reorder and edit a list concurrently.

Rich text fields can embed components as well: `RichText<T>` permits components matching `T` between paragraphs. These docs use `RichText<IDocEmbed>` to embed callout blocks.

:::callout{tone=note title="Shared components"}
Mark a component type with `[Component("banner", Standalone = true)]` to let it also live as its own reusable entry (such as a site-wide banner edited in one place). Use `components.extract` and `components.inline` to convert between embedded and shared components.
:::

A shared component is placed through a `Component<T>` or `Components<T>` field, never a `Ref<T>`: references point to entries of entry and page types. In C#, `Component<T>.Shared<Banner>(id)` places a shared one (`IsShared`, `SharedEntryId`), and reading it gives the entry's fields as its `Value`. A shared component can be read by ID and listed by type, but it has no route, so it has no URL and `resolve` never returns it. Content that should have its own URL or be a reference target of its own (an author, a downloadable report) belongs in an entry or page type, referenced with `Ref<T>`.

A components list holds components only. To place an entry among a page's sections, such as a featured article, give the list a component that references it: a teaser with a `Ref<Article>` and the fields that frame it (a heading, a layout).

```csharp
[Component("articleTeaser")]
public sealed partial record ArticleTeaser : ISection
{
    public string? Heading { get; init; }
    public required Ref<Article> Article { get; init; }
}
```

## References

`Ref<T>` points to one entry and `Refs<T>` points to an ordered list. `T` may be a specific content type, an interface, or `IEntry` to accept any entry. A `Link` holds either an internal reference (with an optional anchor) or an external URL, ensuring navigation menus and CTAs survive page moves and slug changes.

**Required references stay valid in published content.** A required reference cannot target an entry that is not live. Aronia blocks unpublishing or deleting an entry referenced by published required fields unless the same publish updates those referring entries too. Optional references pointing to unpublished entries resolve to `null`, and their generated TypeScript types reflect that.

Every reference across every published version and draft is tracked in a **reference index** within the same database transaction as the write. That index powers "where is this used?" lookups, guards deletes and unpublishes, and determines which cached pages to invalidate on publish.

## Assets

An asset is an entry of a built-in asset type (`Image`, `Video`, `Audio`, or `File`) or of your own: a type marked `[Asset("key")]` that implements `IImage`, `IVideo`, `IAudio`, or `IFile` and has one `[Invariant] AssetBlob? Blob`. Its binary file is stored as an immutable **blob** keyed by SHA-256 hash. Uploading a replacement file creates a new version pointing to a new blob. Typically the file itself is invariant while alt text and captions are localized. Assets follow the same draft-and-publish lifecycle as any other entry, so newly uploaded files stay private until published. See [Media and image transforms](aronia:$media) for presets, focal points, and blob storage.

## Validation rules come from code

Attributes on your C# records define the validation rules, and the domain core enforces them identically across the admin UI, Authoring API, CLI, and MCP:

| In C# | Behavior |
|---|---|
| `required` | Required to publish; drafts may remain incomplete. |
| `string?`, `Ref<T>?` | Optional. |
| `[MinLength]`, `[MaxLength]`, `[Range]`, `[Pattern]`, `[MaxItems]`, `[Format]` | Enforced at publish time (warnings only in drafts). `[Format]` accepts `TextFormats.Email`, `Url`, or `Color`. |
| `[Unique]` | Enforces uniqueness across live entries of the same type, site, and locale at publish time. |
| `[Filterable]`, `[Sortable]` | Creates expression indexes and enables filtering and sorting by the field in the [Query API](aronia:$query-api). |
| `[Searchable(SearchWeight)]` | Indexes text, slug, or rich-text fields for [full-text and vector search](aronia:$search) (`[Title]` is always weight `A`). |
| `[Computed]` | A read-only get-only property evaluated at publish time and stored alongside the entry. |
| `[RichText(Allow = …)]` | Restricts allowed rich-text nodes and marks (e.g. `RichTextFeatures.Basic`). |
| `[AllowComponents<…>]`, `[AllowedIn<…>]` | Declares an explicit union of component types without a shared interface, or restricts an entry type to specific sites. |
| `[RequiresPermission<T>]` | Restricts editing a field to roles holding the `IPermission` type `T` (see [Identity, access, and security](aronia:$security)). |
| `[PersonalData(Placeholder = …)]` | Marks PII fields scrubbed during [`dotnet aronia sync pull --scrub`](aronia:$sync). |
| `[RenamedFrom]`, `[Retired]` | Enables zero-downtime expand/contract [schema migrations](aronia:$schema-migrations). |
| `[Display]`, `[MultiLine]`, `[ReadOnly]`, `[Hidden]`, `[Stega(false)]` | Controls [admin](aronia:$admin) labels, form groups/order, inputs, and click-to-edit stega marking without affecting storage (`Labels.{lang}.resx` translates labels). |

[Field types and attributes](aronia:$field-types) lists every supported C# type, which fields each attribute applies to, and the build diagnostics for misuse.

Building your model project writes `aronia.schema.json`. On startup, the host compares that manifest with the last applied schema and generates a **[schema plan](aronia:$schema-migrations)**: non-destructive steps (such as adding types or fields, renaming with `[RenamedFrom]`, or retiring with `[Retired]`) apply automatically at startup. A plan with a destructive step (pruning a removed field or type with stored data) is held as a whole, its additions and renames too: the host starts in `schemaPending`—reads keep working against the previous schema while writes pause—until you apply the plan explicitly (`dotnet aronia schema apply --allow-destructive` in development, or after approving the plan with `dotnet aronia schema approve` and applying with `--plan <hash>` in staging and production). A plan with a step Aronia can't apply stops the host from starting.

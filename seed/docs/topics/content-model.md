Aronia relies on a small, strict vocabulary: **entry**, **page**, **variant**, **component**, and **reference**. This guide explains each concept, how they fit together, and the design decisions behind them.

## Entries

An **entry** is a content item with one permanent ID. Entries created through the admin UI, [CLI](aronia:$cli), or [Authoring API](aronia:$apis) get a UUIDv7. Entries created by a [plan](aronia:$plans) whose step names a `key` (and gives no explicit `Id`) get a deterministic UUIDv5 derived from the plan's namespace and that key, so re-applying the plan always finds the same entry; an explicit `Id` wins over the derivation, and a keyless step gets a generated ID.

An entry's ID never changes and stays the same across every environment populated by a plan or sync. Operations accept paths and URLs as shorthand, but references always store the ID, so moving or renaming a page does not break links pointing to it.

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

`[Title]` marks the text field that names the entry everywhere: `sys.title`, the admin, pickers, search, and sorting by `title`. If a type has no `[Title]` field, Aronia uses its first non-blank text field that isn't retired and that every reader gets (no `[Visibility]` or `[RequiresPermission]`). An asset whose title is blank uses its blob's file name.

Titles and `[Sortable]` text fields sort by the [language's alphabet](aronia:$field-types#sorting-text) of the document's own locale. In the Query API, missing or empty text sorts last ascending and first descending. `entries.find` sorted by `title` keeps untitled entries last in either direction. `where` still compares values as before.

Deleting an entry unpublishes it and marks it as deleted in place. Nothing is moved to a separate table, so restoring a deleted entry puts it right back where it belonged.

### Starting content

A content type can declare **starting content**: one set of initial field values for new entries of that type. Declare it once per type as a static `StartingContent<T>` property (similar to `Route`), which the generator records in the manifest as `types[].startingContent`. Each type has at most one starting set rather than a menu of templates.

```csharp
[Page("article"), Localized]
public sealed partial record Article : IPage<Article>
{
    public static StartingContent<Article> StartingContent { get; } = StartingContent.For<Article>()
        .Set(a => a.Summary, "What this story is about, in a sentence or two.")
        .Markdown(a => a.Body, """
            ## Overview
            Start with what the reader will learn.
            """)
        .Set(a => a.Sections, [new Hero { Headline = "A banner" }]);

    [Title] public required string Heading { get; init; }
    public string? Summary { get; init; }
    public RichText Body { get; init; } = RichText.Empty;
    public Components<ISection> Sections { get; init; } = [];
}
```

`StartingContent<T>` lives in `Aronia.Abstractions`. Because `.Set(field, value)` and `.Markdown(field, markdown)` are typed, unknown fields and incompatible value types fail C# compilation. The source generator reads the builder chain from syntax through the semantic model, so no model code runs at build time. A partial type can declare its fields and `StartingContent` in separate files.

`.Set` accepts constants, collection expressions without spread elements, and nested `new T { … }` (or `new() { … }`) initializers for components and plain objects. Each selector must name a direct property on the lambda parameter (`a => a.Summary`), and each value must convert implicitly to the field's type. Use `.Markdown(…)` for rich text at the type level and `StartingMarkdown.From("…")` inside a component or plain object initializer (for both `RichText` and `RichText<T>`).

#### When it applies

`entries.create` applies starting content across every surface, filling only top-level fields omitted from its `fields` input. Passing `null`, `""`, `[]`, or an empty rich-text document counts as providing a value, so that field stays as sent. The normal write path validates and normalizes the result, meaning `entry.fields`, `draft.changedFields`, `changes`, and dry runs all reflect the filled values. Starting content can satisfy a `required` field, while `required` fields without starting content still need values before publishing.

Starting content is not a field default. A property initializer (`fields[].default` in the manifest) defines what an empty value is everywhere: old versions, replaced parts, new locales, and added fields in schema plans. Starting content runs only at creation time, and if a top-level field is present in the create input, that value replaces the starting value completely without merging inside components or plain objects.

#### Permissions, locales, and keys

Starting content fills only fields the caller is permitted to write, checking permissions only for the fields and nested fields the starting value actually uses. An unused component type with a restricted field does not block the rest of the starting value. If the caller lacks permission for a field, starting content skips it rather than granting a value or failing creation (though passing that field explicitly in the input is still refused). Fields renamed by the applied model on an older host are skipped the same way.

Localized starting values go into the variant for the entry's creation locale, and invariant values go into the invariant part. Adding a locale later (`entries.addLocale`) does not apply starting content, because a new locale starts as a translation; per-locale starting content is not supported.

Any component keys written inside a starting component list, plain-object list, or rich-text component node (including Markdown directives) are stripped. Each new entry receives freshly generated keys so keys are never shared across entries.

#### What never applies it

Existing entries never change when you add or edit starting content. Plan creates and upserts, environment sync, restores, duplicates, component extraction, and schema plans never apply starting content either. A seed or import that omits a field leaves it empty, keeping repeated plan runs idempotent and exported entries identical across environments. Updating starting content changes the manifest hash without creating a schema plan step.

#### Validation

Markdown is stored as `{ "$markdown": "…" }` in the manifest and converted by the core on create. The build (`ARN0042`) rejects non-constant expressions, nested or static selectors, spread elements, values that do not convert implicitly, references, `[Unique]` fields, page `slug`, singleton `Key`, invalid kinds or constraint violations, integer overflows, disallowed component types, nesting beyond 16 levels, and Markdown over 200,000 characters.

At startup, the host runs the core's validation once over its own compiled model's starting content (checking Markdown nodes, marks, internal links, and the configured rich-text node limit) and refuses to start if it fails. It never runs this check against stored or applied manifests, so older hosts continue running even if the database holds starting content they do not support. See [Starting content](aronia:$field-types#starting-content) in the field types reference for the full rule list.

### Singletons, taxonomies, and plain objects

A **singleton** (`[Singleton]`) allows one entry per site, such as `SiteSettings`. Passing `Key` (`[Singleton(Key = "key")]`) creates a keyed singleton with one entry per site and key value, such as navigation menus. The key must be a required, invariant text field of at most 2,048 bytes. An unkeyed singleton cannot be deleted; a keyed singleton can be deleted, freeing its key for a new entry.

:::callout{tone=note title="A singleton key is fixed at creation"}
Because a singleton's key cannot be changed later, Aronia checks its validation rules (such as `[Pattern]` or `[MaxLength]`) on create rather than waiting for publish.
:::

Every model with pages automatically includes the built-in `Menu` (a keyed singleton) and `Redirect` types from `Aronia.Navigation`, unless the model declares a type with the same key. A `Redirect` maps a path on its site (optionally ending in `/*`) to a `Link` target and status code; with status `410` it has no target and declares the path gone for good. See [Pages and routes](aronia:$routes).

A **taxonomy** type implements `ITerm<T>` (such as `ITerm<Tag>`) instead of `IEntry`. It adds an optional built-in `parent` reference to another term of the same type for hierarchical taxonomies.

A **plain object** is a regular C# record without `[Component]`, such as `SeoMeta` or `CallToAction`. It embeds structured, non-polymorphic fields directly inside an entry or component without needing its own type key.

### Sharing fields between types

Content types are plain C# records, so three ordinary C# tools let several types share fields or be treated alike. The manifest still lists every content type with all of its fields, wherever they were declared.

#### Abstract base records

An abstract base record shares fields across types. A content type inherits every field property of its base records at any depth, along with their attributes (`[Title]`, `[MaxLength]`, `[Localized]`, and so on). The base record's fields come first, followed by the derived type's own fields. The base has no `[Page]`, `[Entry]`, or `[Component]` attribute and is not a content type itself. A derived record can override or redeclare a base field, keeping its place in the order and being read from the most derived declaration. An `override` of a field inherits the attributes it doesn't repeat, and a repeated attribute replaces the base's except `[RenamedFrom]`, which adds earlier keys; a `new` field counts only its own attributes and warns (`ARN0050`) when it drops `[Visibility]`, `[RequiresPermission<…>]`, or `[PersonalData]`. A derived declaration that isn't a field can't hide or override a base field (`ARN0051`). A field's default follows its getter. A getter that returns its own backing field (`get;`, `get => field;`, `get { return field; }`) records its initializer, else the C# default, and its own or an inherited `[Default(…)]` must agree (`ARN0045`). A getter that returns only `base.X` records the base declaration's default by the same rules through every level, ignores this property's initializer, and compares only its own `[Default(…)]` with that default (`ARN0045`); if the base's default can't be read, its own `[Default(…)]` is accepted unchecked, and without one `ARN0012` asks for it. Any other getter ignores its initializer and an inherited `[Default(…)]`, records its own `[Default(…)]` unchecked, and is an error (`ARN0045`) without one. Any property, override or not, with any other getter on a list of plain objects, `Refs`, or `Components` is refused (`ARN0045`, with or without a base field or initializer): write it as an auto-property with `= []`, or return `base.X` only when the nearest base field is concrete, has the same type, and its default is readable. Any `[Default(…)]` on those lists is `ARN0045`: remove it and write `= []`, or an auto-property with `= []` when another getter is involved. Other kinds that can't take `[Default(…)]`, such as single plain objects, rich text, and dates, keep the base's default if it has one, and required or nullable fields record no default without one. A field declared without source, as in a library, keeps its effective `[Default(…)]` or else the C# default, which for a list is an empty list, with no new error; a positional record parameter returns its own backing field, and a partial property takes its getter from the implementation part and its initializer from either part. A positional scalar `[Default(…)]` is `ARN0045` only when it differs from the C# default, asking for an ordinary property with an initializer; `[Default(…)]` on a positional list of plain objects, `Refs`, or `Components` asks for an ordinary property with `= []` (`ARN0045`). A constructor's assignment to a stored field isn't recorded in the manifest: a site constructor that assigns one warns (`ARN0052`), including a base record's constructor in the same compilation and base arguments passed to positional primary-constructor fields.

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

#### Plain objects

A plain object groups related fields, such as `SeoMeta` or an address, into one field that any type can hold and address by name (`seo.title`). Prefer a plain object over a base record when the fields belong together as one unit, or when only some types need them.

#### Interfaces with properties

An interface with properties lets you treat several types alike. An interface extending `IEntry` defines the allowed targets of a reference (`Refs<ITeaser>` accepts every content type that implements `ITeaser`) and of a typed query in C# (`site.Query<ITeaser>()` lists entries of every matching type, each as its own C# type). An interface extending `IComponent` defines the allowed types of a components field (`Components<ISection>`). Each implementing type still declares the fields itself or inherits them from a base record.

```csharp
public interface ITeaser : IEntry
{
    string Heading { get; }
    string? Summary { get; }
}

// Declare the base above as `Content : ITeaser`, and Article and Author both implement it.
```

## Content types from packages

A NuGet package can bring entry and component types into a site's model. The package marks its assembly with a prefix:

```csharp
[assembly: ContentPackage("form")]
```

The site names the package in its model, can limit its entry types to some sites, and can leave component types out:

```csharp
[ContentModel(Include = typeof(IFormInput), Except = [typeof(EmailInput)])]
[AllowedIn(typeof(FormEntry), typeof(MainSite), typeof(DocsSite))]
public sealed partial class SiteModel : IContentModel;
```

- `Include` names any public type of the package. The generator reads the named assemblies' content types, and the plain objects and enums they use, from metadata together with the site's own types. It writes one manifest for the whole model, so schema plans, GraphQL, typed reads, and generated TypeScript treat package types as any other.
- `Except` leaves package component types out. A field naming a left-out type directly is an error (`ARN0048`), and an interface field loses it from its list.
- `[AllowedIn(typeof(T), typeof(Site)…)]` on the model class limits a package entry type to the named sites; without it every site allows it. (A site's own type uses `[AllowedIn<TSite>]` instead.) Existing entries in another site stay stored and served until they are unpublished or deleted.
- A package can ship labels in `Labels.{language}.resx` files, and sets `<AroniaContentPackage>true</AroniaContentPackage>` in its project so they are packed (`ARN0049` warns when it has labels and does not). The site's own label for a key wins, key by key and language by language.
- A package's own build accepts only public entry and component types (no page types), public auto-property fields with constant or `= []` defaults, and no declared constructors. Its type keys start with the prefix it declares, or the prefix followed by an uppercase letter. The [field types reference](aronia:$field-types) lists the rules and diagnostics.
- A package update is an ordinary schema plan: renames, retirements, and removals follow the same rules as the site's own types, and what removes stored content is refused until it is allowed. `Aronia.Testing`'s `ContentPackageReleases.Compare` plans a released manifest against the current one and reports changes a site plan cannot safely apply.

## Pages

A **page** is an entry with a URL route. Page types implement `IPage<T>` and use the `[Page]` attribute:

- Without a route pattern, a page is a **tree page**: its URL is its parent's path plus its own slug, arranged by editors in the site's page tree. A slug is lowercase letters and digits, with `-` and `_` inside, starting and ending with a letter or digit.
- With a route pattern, a page belongs to a **collection**, such as blog posts mounted under a blog landing page by year.

See [Pages and routes](aronia:$routes) for slug rules, tree URLs, and collection route patterns.

Use `[ChildTypes<…>]` and `[ParentTypes<…>]` to constrain where page types can live in the tree, and `[LeafPage]` to forbid child pages. Without those attributes, any page type can nest under any other.

## Variants

Every field on a content type is either **localized** (one value per locale) or **invariant** (one shared value across all locales). Fields are invariant unless the type or the field is marked `[Localized]`, and `[Invariant]` opts a field of a localized type out.

An entry has one **invariant part** and one **variant** for each locale in which it has been written. Each part has its own published version, shared draft, and [changeset drafts](aronia:$changesets), so publishing the Norwegian variant of a page does not touch the English one. An entry is live in a locale when its invariant part is published and, if the type has localized fields, its variant in that locale is also published. Sites declare fallback chains with `[Fallback]`, which apply when content is read.

[Localization](aronia:$localization) covers sites and locales, localizing components, adding a locale to an entry, publishing and translating variants, and what reads return when content is missing in a locale.

### Publish until

An entry can stop being published at a time, for the whole entry or for chosen languages. This is not a scheduled changeset: the end time belongs to what is published, is approved with it, and is kept by later publishes.

- Set it with `publishUntil` in `entries.publish`, or separately with `entries.setPublishUntil` (the `set_publish_until` MCP tool, or `dotnet aronia op entries.setPublishUntil`). `publishUntil: null` cancels it. In `entries.publish`, the end time applies to the languages being published, unless `publishUntilLocales` chooses them (`[]` means the whole entry, its invariant part). In `entries.setPublishUntil`, `locales` chooses the languages (none means the whole entry, its invariant part).
- An entry's end time is the invariant part's; a language ends at the earlier of its own end time and the entry's. Later publishes keep the time, taking a part down clears it, and versions do not hold it.
- Changing or setting it needs `content.publish` and the approval a publish needs, and makes no version. In a changeset it is recorded as a `publishUntil` change applied when the changeset publishes; without one it applies now through the publishing pipeline. It is part of a changeset's content hash and of a confirm token's state only when it is set.
- A time is refused (`referenced`, `liveChildren`, `mountInUse`) if the unpublish would be refused then: live content requires the entry, the page has live children, or something is mounted on it. A later publish that would make an end time impossible is refused with `publishUntilConflict`, and a time that has already passed when it would publish is refused with `publishUntilPassed`, reported before those refusals. A scheduled changeset may be refused with `breaksScheduled` if the time would make it stale.
- When the time comes, the host takes the part down as the system actor, with no changeset. A change emits `entry.publishUntilChanged` and a failed takedown emits `entry.publishUntilFailed`. `entries.get` returns `sys.publishUntil` (the effective time for the locale read), `sys.publishUntilEntry`, `sys.publishUntilLocale`, `sys.publishUntilFailed` and `sys.publishUntilChanged`; `entries.find` summaries carry the same times and the failed problem, and filter with `publishUntilFailed=true|false`.
- Pages below a page are not taken down with it; give each page a time of its own.
- Sync carries the time with published state, and restored mode takes entries down as it does scheduled changesets.

:::callout{tone=note title="Unpublishing one language"}
Unpublishing one language that leaves the entry live in another is refused with `publishUntilConflict` if something that requires the entry would then outlive it through language fallback.
:::

The full rules are in Aronia's [content model specification](https://github.com/oal/aronia/blob/main/docs/spec/03-content-model.md#publish-until).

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

Each component instance has a stable **key**, which is a short ID preserved across reorders and versions. Edits, diffs, plans, and preview markers address components by key (`sections[k:hero].headline`) instead of array index, so they stay pointed at the right item even when the list is reordered. Concurrent edits to the same list field still conflict at the field level. Per-component merging is not supported yet.

### Matched lists

A localized component list can keep the same items in every language while their texts are translated, such as a form's inputs or a list of questions and answers. Mark the localized `Components<T>` field with `[Matched]`, and mark item fields that stay the same in every language with `[Invariant]`:

```csharp
[Page("form"), Localized]
public sealed partial record Form : IPage<Form>
{
    [Title] public required string Heading { get; init; }

    [Matched]
    public Components<IFormInput> Inputs { get; init; } = [];
}

public interface IFormInput : IComponent;

public sealed partial record EmailInput : IFormInput
{
    [Invariant] public string Key { get; init; } = "email";
    public string Label { get; init; } = "";
}
```

- Item keys and their order stay the same in every language. Each language still keeps its own whole list in its own variant and publishes it separately, so what is live can differ until each language is translated and published.
- An item field marked `[Invariant]` keeps the same value in every language. `[Invariant]` on a nested list, single component, or plain object inside a matched item makes that whole value invariant, texts included. Nested component and plain-object lists inside a matched item are matched too; components in rich text are not.
- A write that changes the items or an invariant item field carries the change into the entry's other languages' drafts, saving a draft in each (`entry.draftSaved` per language, with `otherLocales` in the result). The write needs the right to change every one of those languages. A grant limited to one language can change texts only. Removing an item also removes other languages' texts in it, after a checkpoint of each. Its Undo restores the item, its place, and every language's text in one write, keeping later changes; a language added since the removal gets the item too. See [Translating in the admin](aronia:$localization#translating-in-the-admin).
- When such an entry goes into a [changeset](aronia:$changesets), every language with a shared draft goes in together, and the result says which (`languagesEntered`). If the changeset already has another order or another `[Invariant]` value for an item, the changeset's value wins. A `textsLost` warning names the item and says where the other value is kept.
- Publishing some of the languages carries item changes into the shared drafts of the others. An item that is live in a language goes away only when someone removes it. A language whose texts aren't complete can't publish: publish the others without it, or take it out of the changeset with `changesets.removeEntry`, `parts` and `move`, which puts its draft back among the shared drafts.
- Turning `[Matched]` on for a field in use is refused by the schema plan as `unsupported`, because existing languages may differ; put it on a new field and move the content there. Turning it off is an ordinary field change.
- `[Matched]` is allowed only on a localized `Components<T>` field of a page, entry, asset, or standalone component (`ARN0046` otherwise). An `[Invariant]` item field outside any matched list has no effect and warns (`ARN0047`).

Rich text fields can embed components as well: `RichText<T>` permits components matching `T` between paragraphs. These docs use `RichText<IDocEmbed>` to embed callout blocks.

:::callout{tone=note title="Shared components"}
Mark a component type with `[Component("banner", Standalone = true)]` to let it also live as its own reusable entry (such as a site-wide banner edited in one place). Use `components.extract` and `components.inline` to convert between embedded and shared components.
:::

Place a shared component through a `Component<T>` or `Components<T>` field, not a `Ref<T>`. References only point to entry and page types. In C#, `Component<T>.Shared<Banner>(id)` places a shared component (setting `IsShared` and `SharedEntryId`), and reading it returns the entry's fields as its `Value`. A shared component can be read by ID and listed by type, but it has no route, so it has no URL and `resolve` does not return it. Content that needs its own URL or direct references (such as an author or a downloadable report) belongs in an entry or page type referenced with `Ref<T>`.

A shared component can contain other shared components where its fields allow them, but it cannot reference itself directly or indirectly. Publishing refuses cycles with `fieldInvalid` on the field that closes the loop. Reads resolve nested shared components up to 5 levels deep (see [Query API](aronia:$query-api)).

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

`Ref<T>` points to one entry and `Refs<T>` points to an ordered list. `T` can be a specific content type, an interface, or `IEntry` to accept any entry. A `Link` holds either an internal reference (with an optional anchor and an optional query) or an external URL, so navigation menus and CTAs survive page moves and slug changes.

References, links, assets, shared components, and breadcrumbs resolve in the requested locale's reading chain, even inside a document served from a fallback locale. Each target uses its first live document in that chain, while the served document's own fields stay in the locale it was served from. See [Localization](aronia:$localization).

A required reference cannot target an entry that is not live. Aronia blocks unpublishing or deleting an entry referenced by published required fields unless the same publish updates those referring entries too. A reference in a [retired](aronia:$schema-migrations) field (or nested inside one) is not treated as required, except for a shared component, which is always required. Optional references pointing to unpublished entries resolve to `null`, and their generated TypeScript types reflect that.

A shared entry is served on every site, so a required reference on it (`Ref<T>`, `Refs<T>` or an internal `Link`) must target a shared entry. Pointing a required reference from a shared entry to a site's entry is refused with `crossSite`. Create the entry in the target's site (set `site`), or make the reference optional. See [Site entries and shared entries](aronia:$sites#site-entries-and-shared-entries).

A reference marked `[RequiresTargetLanguage]` requires each target to have a variant in every language the entry is published in. The target may be a draft, unpublished, or past its end time; fallback doesn't count. The check runs when the referrer is published, in the published layer plus the shared drafts, and a refusal is `targetLanguageMissing`, naming each field, target and language. Adding the attribute stores nothing and checks nothing until the next publish.

:::callout{tone=note title="A required reference in a retired field can read as null"}
A required reference in or inside a retired field can also resolve to `null`, even though its generated type is not nullable.
:::

Every reference across every published version and each draft's changed fields is tracked in a **reference index** within the same database transaction as the write. That index powers "where is this used?" lookups, guards deletes and unpublishes, and determines which cached pages to invalidate on publish.

## Assets

An asset is an entry of a built-in asset type (`Image`, `Video`, `Audio`, or `File`) or a custom asset type. A custom asset type is marked with `[Asset("key")]`, implements `IImage`, `IVideo`, `IAudio`, or `IFile`, and has one `[Invariant] AssetBlob? Blob` property.

An asset's binary file is stored as an immutable **blob**, identified by its SHA-256 hash. Uploading a replacement file creates a new version pointing to a new blob. Typically the file itself, and an image's decorative mark, are invariant while alt text and captions are localized. Assets follow the same draft-and-publish lifecycle as any other entry, so newly uploaded files stay private until published. See [Media and image transforms](aronia:$media) for presets, focal points, and blob storage.

## Validation rules come from code

Attributes on your C# records define the validation rules, and the domain core enforces them identically across the admin UI, Authoring API, CLI, and MCP:

| In C# | Behavior |
|---|---|
| `required` | Required to publish; drafts can remain incomplete. On a shared entry, a required reference must target a shared entry (see [Sites](aronia:$sites#site-entries-and-shared-entries)). |
| `string?`, `Ref<T>?` | Optional. |
| `[MinLength]`, `[MaxLength]`, `[Range]`, `[Pattern]`, `[MaxItems]`, `[Format]` | Enforced at publish time (warnings only in drafts). `[Format]` accepts `TextFormats.Email`, `Url`, or `Color`. |
| `[Unique]` | Enforces uniqueness across live entries of the same type, site, and locale at publish time. |
| `[Filterable]`, `[Sortable]` | Creates expression indexes and enables filtering and sorting by the field in the [Query API](aronia:$query-api). Value-indexed text and slug values (`[Filterable]`, or `[Sortable]` on slug and non-text fields) hold at most 2,048 bytes (UTF-8); `[Sortable]`-only text fields are sorted by their language sort key instead. See [Sorting text](aronia:$field-types#sorting-text) for language-aware sorting. |
| `[Searchable(SearchWeight)]` | Indexes text, slug, rich-text, or reference (`Ref<T>`, `Refs<T>`) fields anywhere on an entry type or in its embedded components and plain objects (including components in rich text) for [full-text and vector search](aronia:$search) (`[Title]` is always weight `A`). References index the target's published title. Vector search is the opt-in `AddVectorSearch()` package (Postgres with pgvector), not core. |
| `[Computed]` | A read-only get-only property evaluated at publish time and stored with the entry. It does not inherit the visibility of its inputs, but can have [rules of its own](aronia:$visibility). |
| `[RichText(Allow = …)]` | Restricts allowed rich-text nodes and marks (e.g. `RichTextFeatures.Basic`). |
| `[AllowComponents<…>]`, `[AllowedIn<…>]` | Declares an explicit union of component types without a shared interface, or restricts an entry type to specific sites. |
| `[RequiresPermission<T>]` | Restricts editing a field to roles holding the `IPermission` type `T` (see [Identity, access, and security](aronia:$security)). |
| `[PersonalData(Placeholder = …)]` | Marks PII fields scrubbed during [`dotnet aronia sync pull --scrub`](aronia:$sync) and never sent to the embedding provider. |
| `StartingContent<T>` (static property) | Values a new entry of this type starts with, applied by `entries.create` to fields its input leaves out; see [Starting content](#starting-content). Invalid content is `ARN0042`. |
| `[RenamedFrom]`, `[Retired]` | Enables zero-downtime expand/contract [schema migrations](aronia:$schema-migrations). |
| `[RequiresTargetLanguage]` | A `Ref<T>` or `Refs<T>` field whose targets must have a variant in every language the entry is published in (`targetLanguageMissing`; `ARN0053` on any other field). See [References](#references). |
| `[Display]`, `[MultiLine]`, `[ReadOnly]`, `[Hidden]`, `[Stega(false)]` | Controls [admin](aronia:$admin) labels, form groups/order, inputs, and click-to-edit stega marking without affecting storage (`Labels.{lang}.resx` translates labels). A computed property takes `[Display]` (without `Placeholder`) and `[Hidden]` too. |

### Publish checks in code

A content type can also have checks that run when it is published. Write a class implementing `IValidator<T>` for an entry type (or an interface it has) and register it with `cms.AddValidator<TEntry, TValidator>()`:

- The check runs synchronously in the publish's transaction, on the typed values that are about to go live, once per language being published (or once with `ValidationContext.Locale` null for a type without variants).
- It returns `ValidationProblem` items: a JSON pointer into the entry's fields, a `LocalizedText` title in English and Norwegian, and optional `Detail` and `Hint`. A refusal has reason `checkFailed`; at most 100 problems per check and language are reported.
- Keep checks quick and make no network calls. A check that throws refuses the publish with an internal error.
- Checks run on every publish, and whenever publishing is validated ahead: `changesets.validate`, `entries.validate`, scheduling, and dry runs.

See [Field types and attributes](aronia:$field-types) for the model's other rules, and the [Authoring API](aronia:$authoring-api#validation) for how a `checkFailed` problem is shaped.

### Computed properties

A `[Computed]` property is not validated as input or localized, and is never rich text or a component field. Put `[MaxLength]`, `[MinLength]`, `[MaxItems]`, `[Range]`, `[Pattern]`, `[Unique]`, `[Localized]`, `[Invariant]`, `[RichText]`, `[Searchable]`, `[Filterable]`, `[Sortable]`, `[Retired]`, `[RenamedFrom]`, and `[AllowComponents<…>]` on the fields it is computed from; they are refused on the computed property (`ARN0025`).

A computed property can take `[Display]` with `Name`, `Description`, `Group`, and `Order`, and `[Hidden]`. Translate its label and description in `Labels.{lang}.resx` under `{type}.{computed}` and `{type}.{computed}:description`. `[Hidden]` affects only the admin; the APIs still return the value. `Placeholder`, `[ReadOnly]`, `[MultiLine]`, and `[Format]` are `ARN0030` on it.

[Field types and attributes](aronia:$field-types) lists every supported C# type, which fields each attribute applies to, and the build diagnostics for misuse.

Building your model project writes `aronia.schema.json`. On startup, the host compares that manifest with the last applied schema and generates a [schema plan](aronia:$schema-migrations).

Non-destructive steps, such as adding types or fields, renaming with `[RenamedFrom]`, or retiring with `[Retired]`, apply automatically at startup.

Apply the plan with `dotnet aronia schema apply --allow-destructive` in development, or, with `dotnet aronia schema approve` opening the approval page for a person to approve with a passkey, apply it with `--plan <hash>` in staging and production.

:::callout{tone=warning title="Destructive schema steps pause writes until the plan is applied"}
Destructive steps hold the whole plan, including its additions and renames. Content that an older host saves while the new one is applying its plan counts too: a removal that had nothing to remove can become destructive, and then waits for approval. Until the plan is applied, the host starts in `schemaPending`: reads continue against the previous schema and writes pause.
:::

Unapplicable steps stop the host from starting.

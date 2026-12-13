Aronia uses a small set of words, and uses them strictly: **entry**, **page**, **variant**, **component**, **reference**. This guide explains what each one is, how they fit together, and the decisions behind them.

## Entries

An **entry** is a piece of content with one stable id. An entry made in the admin, the CLI or the API gets a UUIDv7; an entry a [plan](aronia:$plans) creates gets a UUIDv5 of the plan's namespace and the step's key, so applying the plan again finds it. The id never changes, and it is the same in every environment that received the entry through a plan or a sync. Paths and URLs are accepted wherever an operation takes an entry, but references store the id, so moving a page never breaks a link to it.

An entry has exactly one **content type**, fixed when it is created. Content types are C# records:

```csharp
[Entry("person"), Display("Person")]
public sealed partial record Person : IEntry
{
    [Title, MaxLength(80)]
    public required string Name { get; init; }

    public Asset<Aronia.Assets.Image>? Photo { get; init; }
}
```

Deleting an entry unpublishes it and marks it deleted. Nothing moves anywhere, so restoring it needs no memory of where it was.

## Pages

A **page** is an entry with a route. A page type implements `IPage<T>` and is declared with `[Page]`:

- Without a route pattern it is a **tree page**: its URL is its parent's path plus its own slug, and editors arrange it in the site's tree.
- With a route pattern it is a **collection**, such as blog posts mounted under the blog page by year. See [Pages and routes](aronia:$routes).

`[ChildTypes<…>]` and `[ParentTypes<…>]` limit which pages may go where in the tree, and `[LeafPage]` says a page has no children. Without them, any page may be a child of any other.

## Variants

A content type's fields are either **localized**, with one value per locale, or **invariant**, with one value shared by every locale. `[Localized]` on the type makes its fields localized by default, and `[Invariant]` opts a field out.

An entry has one **invariant part** and one **variant** per locale it has been written in. Each part has its own published version, its own shared draft and its own changeset drafts. So publishing the Norwegian variant of a page doesn't touch the English one, and a translator can't publish someone else's half-finished edit by accident.

```sh
dotnet aronia get /about --locale nb      # the Norwegian variant
dotnet aronia locale add /about nb        # start a new variant
```

An entry is **live** in a locale when its invariant part is published and, if the type has localized fields, its variant in that locale is published too. A variant can't go live before the invariant part, and the check runs when a publish is validated, so a scheduled changeset is refused when you schedule it rather than when it comes due.

Each site declares a fallback chain per locale with `[Fallback]` on the site. Without one, a locale falls back to the site's default locale. Fallback is applied when content is read, and nothing is copied.

```csharp
[Site("main", "en", "nb", "nb-NO"), Fallback("nb-NO", "nb", "en")]
public sealed partial class MainSite : ISite;
```

- **Entries returned by reference or listing** fall back: an author, a teaser or the site settings come from the first locale in the chain where they are live. The response says which locale it served.
- **Pages don't, by default.** A page has a URL in a locale only when it is live there, so an untranslated page isn't served (`FallbackRouting.None`, a 404). `FallbackRouting.Redirect` redirects to the fallback locale's URL instead, and `FallbackRouting.Canonical` serves the fallback content with a canonical link to it. See [Pages and routes](aronia:$routes).
- **Fields don't, by default.** With `FieldFallback = true` on the site, an empty optional localized field of a live variant shows the fallback locale's value.

## Components

Aronia has exactly two ways to build content out of other content: **components**, which are embedded in an entry, and **references**, which point to other entries.

A field of type `Component<T>` holds one component, and `Components<T>` holds an ordered list. `T` is a component type, or an interface that several component types implement:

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

The generated TypeScript is a discriminated union on `type`, so a front end's `switch` over the sections is checked for every case.

Every component has a **key**, a short id that stays the same across reorders and versions. Edits, diffs, plans and preview paths address components by key (`sections[k:hero].headline`), never by position, so two people reordering and editing a list at the same time don't overwrite each other.

A rich-text field can hold components too: `RichText<T>` allows the component types `T` names between its paragraphs. These docs use one for their callouts.

:::callout{tone=note title="Shared components"}
A standalone component type can also live as its own entry and be used from many pages, such as a banner edited in one place. `components.extract` and `components.inline` convert between the two.
:::

## References

`Ref<T>` points to one entry, and `Refs<T>` to an ordered list. `T` is a content type or an interface, and `Ref<IEntry>` accepts any entry. A `Link` is either a reference with an optional anchor, or an external URL, so menus and calls to action survive moves and renames.

**Required means required in published content too.** A required reference can't point to an entry that isn't live. Aronia refuses to unpublish or delete an entry that published required references point to, unless the same publish changes those referrers as well. Optional references to an entry that isn't live come back as `null`, and their generated types say so.

Every reference, from every published version and every draft, is recorded in a **reference index** in the same transaction as the write. It answers "where is this used?", protects deletes and unpublishes, and decides which cached pages a publish purges.

## Assets

An asset is an entry whose content type derives from a built-in asset type: `Image`, `Video`, `Audio` or `File`. Its file is a **blob**, stored by its SHA-256 and never changed. Replacing the file makes a new version with a new blob. The file is typically invariant, while alt text and captions are localized. Assets are drafted and published like everything else, so an uploaded image isn't public until it is published.

## The rules come from the code

The attributes on a type are its rules, and the domain core enforces them on every surface: the admin, the Authoring API, the CLI and MCP.

| In C# | Means |
|---|---|
| `required` | Required when publishing. Drafts may be incomplete. |
| `string?`, `Ref<T>?` | Optional. |
| `[MinLength]`, `[MaxLength]`, `[Range]`, `[Pattern]`, `[MaxItems]`, `[Format]` | Checked when publishing; a draft only warns. `[Format]` takes `TextFormats.Email`, `Url` or `Color`. |
| `[Unique]` | No other live entry of the type in the same site and locale may have the same value. Checked when publishing. |
| `[Filterable]`, `[Sortable]` | The Query API can filter and sort listings by it. |
| `[Computed]` | A get-only property, evaluated when the entry is published and stored with it. |
| `[Display]` | Labels and help text for the admin. They change no storage. |

Building the model writes `aronia.schema.json`. The host compares it with the schema it last applied and applies the difference as a **schema plan**: additions apply on their own, and removals need confirmation.

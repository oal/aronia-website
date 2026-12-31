A site has one or more locales. Each field of a content type is either **localized**, with one value per locale, or **invariant**, with one value shared by every locale. This guide covers how sites declare their locales, how the model decides which fields are localized, how variants are added, published, and translated, and what reads return when content is missing in a locale. For the attributes themselves, see [Field types and attributes](aronia:$field-types).

## Sites and locales

A site lists its locales in `[Site]`. The first one is the site's **default locale**: reads and writes that name no locale use it.

```csharp
[Site("main", "en", "nb", "nb-NO", UrlStrategy = UrlStrategy.LocalePrefixExceptDefault)]
[Fallback("nb-NO", "nb", "en")]
public sealed partial class MainSite : ISite;
```

A locale code is a language of two or three lowercase letters, optionally followed by subtags, each of two to eight alphanumeric characters (`en`, `nb-NO`, `de-CH`). The build refuses a site with no locales, an invalid or repeated code, or `UrlStrategy.SingleLocale` with more than one locale (`ARN0017`).

`UrlStrategy` sets how a locale appears in the site's URLs:

| Value | URLs |
|---|---|
| `Default` | `SingleLocale` for a site with one locale, `LocalePrefix` otherwise. |
| `SingleLocale` | One locale, no prefix: `/news/hello`. |
| `LocalePrefix` | Every path starts with its locale: `/en/news/hello`, `/nb/nyheter/hei`. |
| `LocalePrefixExceptDefault` | Every path but the default locale's starts with its locale: `/news/hello`, `/nb/nyheter/hei`. |
| `HostPerLocale` | Each locale on its own host, no locale in the path. The hosts are each locale's origin in configuration (`Aronia:Sites:{site}:Locales:{locale}:Origin`). A missing locale origin is refused at startup only for a site named under `Aronia:Sites` outside development/test. An unnamed site warns only when the host serves several sites and is not in development. |

On a `HostPerLocale` site, a path doesn't indicate its locale, so reads by path must specify the locale or resolve the full URL. See [Pages and routes](aronia:$routes) for routing and [Configuration](aronia:$configuration) for origins.

Changing `[Site]` locales affects the [schema plan](aronia:$schema-migrations):

| Change | Effect on the schema plan |
|---|---|
| Adding a locale | Applied as a schema plan step. Existing entries do not get a variant in the new locale until one is written. Entries of types without localized fields (such as site settings) are live in it right away. |
| Changing the default locale | With `LocalePrefixExceptDefault`, changing which locale comes first changes the URLs of both locales. The plan moves every page to its new URL and redirects the old one, so `/news/hello` becomes `/en/news/hello` when `nb` becomes the default. |

:::callout{tone=warning title="Removing a locale is not a schema-plan step"}
Removing a locale cannot be applied by the schema plan because its variants and routes would have no locale. Unpublish and delete them first with a content migration.
:::

## Localized and invariant fields

Fields are invariant unless the model says otherwise.

- **`[Localized]` on a type** makes its fields localized by default. Mark a field `[Invariant]` to share it across locales.
- **`[Localized]` on a field** of a type without it makes that one field localized.
- A field can't be both (`ARN0021`).

```csharp
[Page("article"), Localized]
public sealed partial record Article : IPage<Article>
{
    [Title, MaxLength(120)]
    public required string Heading { get; init; }   // localized

    public RichText Body { get; init; } = RichText.Empty;   // localized

    [Invariant]
    public DateOnly? EventDate { get; init; }   // one value in every locale

    [Invariant]
    public Ref<Person>? Author { get; init; }
}

[Entry("product")]
public sealed partial record Product : IEntry
{
    [Title]
    public required string Sku { get; init; }   // invariant

    [Localized]
    public string? Description { get; init; }   // localized

    public decimal Price { get; init; }   // invariant
}
```

A page's built-in `slug` follows its type: it is localized on a `[Localized]` page type and invariant otherwise. A page type without `[Localized]` has the same slug in every locale.

`[Localized]` goes on entry, page, and asset types and on standalone component types. The built-in asset types (`Image`, `Video`, `Audio`, and `File`) are localized, with an invariant `Blob` (and an invariant `Decorative` boolean on `Image`). The file is the same in every locale while alt text and captions are translated. The built-in `Menu` is localized too, with an invariant `Key`.

### Components, objects, and lists

A component embedded in an entry belongs to the field that holds it, so it is localized or invariant as a whole with that field:

- `[Localized]` on a component type that isn't `Standalone` is refused (`ARN0021`). Localize the field that holds the component instead.
- `[Localized]` on the fields of a component type or a plain object is refused for the same reason (`ARN0021`). `[Invariant]` on such a field is an invariant item field: it stays the same in every language of a [matched list](aronia:$content-model#matched-lists), and does nothing outside one (`ARN0047`).

```csharp
[Page("landing"), Localized]
public sealed partial record Landing : IPage<Landing>
{
    [Title]
    public required string Heading { get; init; }

    // Localized with the type: each locale has its own list of sections, each section with its own text.
    public Components<ISection> Sections { get; init; } = [];

    // Shared: one list in every locale, text included.
    [Invariant]
    public Components<ISection> Footer { get; init; } = [];
}
```

The same goes for a plain object (`SeoMeta`), a list of plain objects, and a list of primitives: the field's localization covers everything in it.

When a list's items should stay the same in every language while their texts are translated, mark it `[Matched]`:

```csharp
[Page("form"), Localized]
public sealed partial record Form : IPage<Form>
{
    [Matched]
    public Components<IFormInput> Inputs { get; init; } = [];
}

public sealed partial record EmailInput : IFormInput
{
    [Invariant] public string Key { get; init; } = "email";
    public string Label { get; init; } = "";
}
```

A matched list keeps the same items in the same order in every language, and a write to its items or an `[Invariant]` item field carries the change into the other languages' drafts. See [Matched lists](aronia:$content-model#matched-lists).

A standalone component type (`[Component("banner", Standalone = true)]`) can live as its own entry, so it takes `[Localized]` and `[Invariant]` like an entry type. A shared component placed on a page resolves in the requested locale's reading chain through its own variants, even when the page itself came from a fallback locale.

### Changing a field's localization

Localizing an invariant field is a schema plan step that applies automatically. Each variant reads the invariant value until it sets its own. When a type gains its first localized field, the plan gives each of its entries a variant per locale holding the localized values, published where the entry is.

:::callout{tone=warning title="Making a field invariant needs a content migration"}
Making a localized field invariant cannot be planned automatically because one locale's value would have to win. Add an invariant field, move the values with a content migration, and retire the old field. See [Schema and content migrations](aronia:$schema-migrations).
:::

## Variants

An entry has one **invariant part**, holding its invariant fields, and one **variant** for each locale it has been written in. A type with no localized fields has only the invariant part, which is served in every locale.

Each part has its own published version, its own [shared draft](aronia:$changesets), and its own changeset drafts. Publishing the `nb` variant on its own never touches `en`. By default, `entries.publish` publishes *every* variant that has unpublished changes in the shared draft. Pass `locales` or use a changeset to keep an unfinished `nb` draft from going live with an `en` edit.

An entry is **live** in a locale when its invariant part is published and, if its type has localized fields, its variant in that locale is published. A variant cannot go live while the invariant part has never been published. Validation reports `invariantNotPublished`, with a fix that adds the invariant draft. Because this is checked when a publish is validated, a scheduled changeset with the problem fails when it is scheduled rather than when it comes due.

### Adding a locale to an entry

A variant is created by the first write in its locale, or explicitly with `entries.addLocale`. It starts empty (apart from values a field carried before it was localized, which it keeps) or as a copy of another locale's current values (`from`), with optional first values, as a draft: nothing is published. A copy leaves out fields you don't have the [permission](aronia:$permissions) to set, and computed and retired fields; a `fieldNotCopied` warning names each permission-denied one.

```sh
dotnet aronia locale add /about nb --from en     # the nb variant, copied from en
dotnet aronia set /about heading="Om oss" --locale nb
dotnet aronia publish /about --locale nb
```

The same operation is `add_locale` over [MCP](aronia:$mcp-tools) and `POST /api/authoring/v1/entries/{entry}/locales` over the [Authoring API](aronia:$authoring-api). The locale must be one of the entry's site's locales (or, for a shared entry with no site, one of any site's locales). It is refused for a type without localized fields (`notSupported`) and for a locale the entry already has (`variantExists`), and its `fields` can contain only localized fields.

Reads and writes target one locale at a time using `--locale` in the CLI or `locale` in an operation's input, or the site's default locale when none is given. A read combines the invariant part with the locale's variant, and `sys.locales` lists the variants the entry has. A write routes each field to the part that holds it, so one patch can change both.

### Publishing variants

`entries.publish` publishes the invariant part and every variant with unpublished changes. `locales` picks variants (`[]` publishes the invariant part alone), and `invariant: false` excludes the invariant draft. `entries.validate` takes the same `locales` and `invariant` for the first entry. `publishUntilLocales` chooses which parts an end time set with that publish applies to (`[]` means the whole entry, its invariant part). `entries.unpublish` takes `locales` too, to take some variants offline. Unpublishing a part keeps its values as a draft, so publishing it again brings it back.

In the admin, the publish dialog ticks only the language you have open, and you tick the other languages that go with it. Shared fields go with any ticked language, and alone when you tick none. See [The entry editor](aronia:$admin-editor#publish).

A [changeset](aronia:$changesets) holds drafts per part. `changesets.addEntry` forks the parts named in `parts` (`invariant` and locale codes), so a translation can go into its own changeset and be reviewed and published together, while other work on the entry stays in the shared draft or another changeset. `entries.addLocale` takes `changeset` to start the variant there.

A tree page can be published in a locale only where its parent is live in that locale. Publishing a page's `nb` variant under a parent that is live only in `en` fails with `parentNotLive`: publish the parent's `nb` variant first, or in the same changeset.

### Translating in the admin

The bar in the [admin](aronia:$admin) has a language menu while an entry is open. On a phone, it is in the "…" menu. It lists the variants the entry has, in site order, with each one's status, under a "Languages" heading. Under a separate "Not translated yet" heading, it offers **Add {language}** for any locale the entry has no variant in. The new variant starts as a copy of an existing locale or with empty fields (invariant fields keep their values). It is created in the draft or in the request you are working in.

**Translate**, beside Browse and Edit in the bar, puts the form on the stage and shows another locale's value read-only next to each localized field. It is offered for a type with languages on a site with more than one. **Compare with** picks the other locale.

It remembers the compare locale last used in this tab and reuses it when the editor opens, if the entry has a variant in that locale and it is not the locale being edited. Otherwise it uses the site's default locale, unless the form is already in it. In that case it uses the locale last opened for that entry, else the first other variant.

Each value has a **Copy** button that sets it in the field being edited. It shows "Same as current" when the two agree, and "Not in {language}" when the other locale has no such item. Components, objects, and lists are matched item by item. A component embedded in rich text gets no translation aside. Invariant fields are not repeated.

In a [matched list](aronia:$content-model#matched-lists), such as a form's inputs, adding or moving an item does the same in every language. An empty text shows what another language has as a hint, and the language menu marks a language with missing texts. Removing an item asks first when another language has text in it.

The removal's message has **Undo**, which puts the item and its text back in every language in one save. Text typed later in other items stays, and the message says which changes were kept. If a language's saved version is gone, the item comes back there without text and the message says so. Closing the message, removing another item, or leaving the field ends the chance to undo.

When you publish a matched list, choose the languages as for any entry; each that isn't ready says what is missing. Asking for approval or scheduling takes every language with a draft along, names what is missing in any incomplete one, and the request's page offers to take it out again.

To keep a translator to their languages, limit their grant to locales (`--grant editor,locales=nb|nb-NO` with `dotnet aronia users set-roles`, or `Locales` under [`Aronia:Access:Grants`](aronia:$configuration)). The grant then lets them change those locales' variants only. A locale limit never covers the invariant part: shared fields, an entry's place in the tree, and deleting or moving it.

## Fallback

Each locale of a site has a **fallback chain**: the ordered list of locales a read checks when an entry isn't live in the requested locale. `[Fallback]` declares one per locale, listing other locales of the site once each. Without one, a locale falls back to the site's default locale, and the default locale has no chain. Entries by ID, listings, singletons, and routes use a declared chain as written, so end it with the default locale when that should be the last resort. References also follow each fallback's own chain.

```csharp
[Site("main", "en", "nb", "nb-NO"), Fallback("nb-NO", "nb", "en")]
public sealed partial class MainSite : ISite;
```

Fallback happens when content is read. Nothing is copied, so publishing the `nb` variant later replaces the fallback immediately.

Reference lookups use the requested locale's **reading chain**: its fallback chain followed by each fallback's own chain, in first-seen order without duplicates. For example, if `nn` falls back to `nb` and `nb` falls back to `en`, reading `nn` checks `nn`, `nb`, and `en` in order. Cycles stop once every reachable locale is already in the chain. Entries by ID, listings, singletons, routes, and publish validation still use the ordinary fallback chain.

### What reads return

| Read or rule | Fallback behavior |
|---|---|
| Entries by ID, listings, and singletons | Served from the first locale in the chain where the entry is live. The entry's `locale` (`EntryRead<T>.Locale` in C#) indicates which locale was served, and `sys.requestedLocale` (`RequestedLocale` in C#) indicates the requested one. |
| References, links, assets, shared components, and breadcrumbs | Resolve in the requested locale's reading chain, even inside a document served from a fallback locale. Each target uses its first live document in that chain for its title, URL, locale, and expanded fields at every nesting level. The served document's own fields stay in the locale it was served from. |
| Listings | Include entries that exist only in a later locale of the chain, served in that locale. To keep only entries with content in the requested locale, filter on it with `where[locale]=nb` in the [Query API](aronia:$query-api), or `.Where("locale", "nb")` in a C# query. |
| Pages by path | Do not fall back by default: a page has a URL in a locale only when it is live there. See [Fallback routing](#fallback-routing) to change this with `FallbackRouting` on `[Site]`. A page served by canonical fallback routing is read in the locale of its route. |
| Search | Reads one locale, with no fallback. |
| Required references | Satisfied when their target is live somewhere in the referring locale's fallback chain, so an `nb` page can require an author who is live only in `en`. |

If the reader cannot access a target's first document in the reading chain, that target is omitted as if it were not live. Aronia never falls back to a later locale's document instead.

### Fallback routing

`FallbackRouting` on `[Site]` controls what happens for a path in a locale where a page isn't live, when it is live in its fallback chain:

| Value | `/nb/x` when only `en` is live |
|---|---|
| `None` (default) | 404. Links and alternates use the `en` URL. |
| `Redirect` | A 302 to the `en` URL. |
| `Canonical` | The `en` content at `/nb/x`, with `rel=canonical` to the `en` URL. |

```csharp
[Site("main", "en", "nb", FallbackRouting = FallbackRouting.Redirect)]
public sealed partial class MainSite : ISite;
```

### Field fallback

Setting `FieldFallback = true` on `[Site]` fills gaps inside a live variant. When an optional localized field is null in the served locale, reads return the first non-null value along the locale's fallback chain. Required fields never fall back, because a live variant already has them. This suits a site translated a field at a time.

Field fallback applies to Query API reads and to in-process reads, for both listed and expanded entries. The Authoring API and the admin always show each variant's own values. Only fields selected by the read count for visibility: a value lent by a restricted lender for a selected field makes the response private, whereas a restricted lender that only has a value for an unselected field does not.

```csharp
[Site("main", "en", "nb", FieldFallback = true)]
public sealed partial class MainSite : ISite;
```

## Localized singletons

A [singleton](aronia:$content-model) such as the site settings or a menu is an entry like any other, so a `[Localized]` singleton has a variant per locale and falls back like any entry read by type. Keep words editors change per language there (a footer note, a button label) rather than in code, and mark what is the same everywhere `[Invariant]`. A keyed singleton's key field must be invariant (`ARN0026`).

```csharp
[Entry("siteSettings"), Singleton, Localized]
public sealed partial record SiteSettings : IEntry
{
    public string? FooterNote { get; init; }

    [Invariant]
    public Link? HeaderLink { get; init; }
}
```

In a Razor component, `await Request.Site.SingletonAsync<SiteSettings>()` reads it in the request's locale.

## Rendering locales

A front end reads in one locale per request. In-process Razor sites take it from the route: `SiteRequest.Locale` is the request's locale, and a page renders in that locale's culture, so `IStringLocalizer` with `.resx` files translates the template's own words and formats dates and numbers accordingly.

`<PageHead XDefault="en" />` writes the page's canonical link and an `hreflang` alternate for each locale with a route for the page (live locales, plus fallback-route locales when `FallbackRouting` is not `None`). `SiteRequest.Alternates()` returns the same list for building a language menu. See [Front ends](aronia:$front-ends) for culture options and for headless sites, which pass `locale` to the Query API.

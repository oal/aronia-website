This page lists every C# type a content model can use for a field, every attribute the model reads, and every diagnostic the build reports for the model. For how the pieces fit together, read [The content model](aronia:$content-model) first; for what happens when the model changes, see [Schema migrations](aronia:$schema-migrations).

A field is a public instance property with a getter and a public or internal `init` or `set` accessor. Its key is the property name in camelCase (`ReleasedOn` is `releasedOn`). Keys, type keys, and enum member keys start with a lowercase letter and hold only letters and digits, at most 64 characters (`ARN0008`).

## Field types

The kind is the field's `kind` in `aronia.schema.json`. The JSON is the value as the Authoring API takes it and the Query API returns it.

| C# type | Kind | JSON | Notes |
|---|---|---|---|
| `string` | `text` | `"…"` | `[Format]` adds `email`, `url`, or `color` as the field's `format`. Can't contain U+0000. |
| `int` | `number`, format `int32` | `42` | A whole number from -2147483648 to 2147483647. |
| `long` | `number`, format `int64` | `42` | A whole number within ±9007199254740991, so JavaScript reads it exactly. |
| `double` | `number`, format `float64` | `4.5` | A finite number. |
| `decimal` | `decimal` | `"19.99"` | A string, so no precision is lost. A JSON number is accepted on write. At most 28 significant digits. Filters take `eq`, `ne`, `in`, `nin`, and `exists`; the Query API doesn't sort on a decimal. |
| `bool` | `boolean` | `true` | |
| `DateOnly` | `date` | `"2027-03-01"` | |
| `TimeOnly` | `time` | `"09:30:00"` | `HH:mm`, `HH:mm:ss`, and fractional seconds are accepted on write; a read keeps the fraction when there is one. |
| `DateTimeOffset` | `instant` | `"2027-03-01T09:30:00Z"` | RFC 3339 with an offset on write; stored and returned in UTC. `DateTime` is refused (`ARN0001`): use `DateTimeOffset` for an instant or `DateOnly` for a date. |
| An enum | `enum` | `"draft"` | The member's key: its name in camelCase, or its `[EnumKey]`. The manifest names the enum, listed under `enums`. Not `[Flags]`, at least one member, no two members with one value (`ARN0024`). |
| `Slug` | `slug` | `"hello-world"` | Lowercase letters and digits separated by single hyphens, checked when a publish is validated. Every page has a built-in `slug` field. |
| `GeoPoint` | `geo` | `{ "lat": 59.9, "lng": 10.7 }` | Latitude -90 to 90, longitude -180 to 180. |
| `JsonElement` | `json` | Any JSON | An escape hatch with no schema, validation, or typed front-end shape: a warning (`ARN0023`). Prefer a plain record. |
| `RichText` | `richText` | `{ "type": "doc", "attrs": { "schemaVersion": 1 }, "content": [ … ] }` | A ProseMirror-shaped document under a schema Aronia owns, validated on every write. Embeds components only when `[AllowComponents<…>]` names them. |
| `RichText<T>` | `richText` with `components` | The same | Also embeds components of the types `T` allows: a component type, or an interface several implement. |
| `Link` | `link` | `{ "kind": "internal", "ref": { "id": … }, "anchor", "query" }` or `{ "kind": "external", "href": … }` | An external `href` has a safe scheme (`https`, `http`, `mailto`, `tel`) or is a relative path. Reads add `url`, where the link goes (an internal link's current URL with its query and anchor), and an internal link's `ref` is a reference stub. In C#, a link as read has `Kind`, `EntryId`, `Anchor`, `Query`, `Href`, `Url`, `Title`, and `UrlLocale`. |
| `Ref<T>` | `ref` with `targets` | `{ "id": … }` on write (or the ID alone) | `T` is a content type, an interface, or `IEntry` for any entry; a component type is refused (`ARN0020`). Reads return a stub (`id`, `type`, `sys` with `title`, `url`, and `locale`), or the entry when `select` expands it. |
| `Refs<T>` | `refs` with `targets` | `[ … ]` of references | An ordered list. |
| `Asset<T>` | `asset` with `targets` | A reference | `T` is an asset type (`Aronia.Assets.Image`) or an asset interface (`IImage`). Reads return an asset stub: the reference stub plus `url`, `mediaType`, `width`, `height`, `alt`, `focalPoint`, and `placeholder`. See [Media and image transforms](aronia:$media). |
| `Component<T>` | `component` with `components` | `{ "key", "type", "sys": { "ref" }, "fields": { … } }` | One embedded component, or a shared one (`sys.ref` names its entry). `T` is a component type or an interface that extends `IComponent`. |
| `Components<T>` | `components` with `components` | `[ … ]` of components | An ordered list. Components nest at most 4 levels deep. |
| `IReadOnlyList<T>` of a primitive | `list` with `item` | `[ … ]` | `T` is `string`, a number type, `decimal`, `bool`, `DateOnly`, `TimeOnly`, `DateTimeOffset`, an enum, `Slug`, or `GeoPoint`. Items can't be null. |
| A plain record | `object` with `object` | `{ … }` | Its fields, by key. See [Plain objects](#plain-objects). |
| `IReadOnlyList<T>` of a plain record | `objects` with `object` | `[ { "key", "fields": { … } } ]` | Each item gets a key, like a component, so it keeps its identity across reorders. |
| `AssetBlob` | `blob` | `{ "sha256", "name", "focalPoint", … }` | Only in an asset type, as its one `Blob` property. The server fills in the media type, size, dimensions, and duration. |

Any other type is `ARN0001`, among them `float`, `Guid`, `DateTime`, and other collection types. A list of references or components is `Refs<T>` or `Components<T>`, never `IReadOnlyList<Ref<T>>`.

### Required, optional, and defaults

- **`required`** makes a field required to publish. A draft can leave it empty, and a draft write returns a warning. Empty means null, an empty string, an empty rich-text document, or an empty list. A required reference or link must point to an entry that is live, so publishing stays consistent.
- **A nullable type** (`string?`, `int?`, `Ref<T>?`) makes a field optional, with no value by default.
- **An optional field that isn't nullable** needs a default the manifest can record, or the build fails (`ARN0012`). Numbers default to `0`, `bool` to `false`, and an enum to its member with the value 0. Otherwise, give a constant initializer (`= "draft"`, `= 10`, `= string.Empty`), `= RichText.Empty` for rich text, `= []` for a list, or `= new()` for a plain object whose fields all have defaults. Dates, times, instants, `GeoPoint`, links, references, assets, and components have no recordable default, so make them `required` or nullable.
- **Lists are never null.** `Refs<T>`, `Components<T>`, and lists of primitives are declared non-nullable with `= []`, or `required` to require at least one item. A list of plain objects can't be `required`.

A field's kind is checked on every write: a number field never holds a string. Required fields and constraints are checked when a publish is validated, and a draft write returns them as warnings.

### Plain objects

A plain object is a class or record declared in the model's source that isn't a content or component type and isn't generic. It groups fields under one key (`seo.title`), without its own type key. It:

- needs an accessible parameterless constructor (`ARN0022`), so positional records don't work, and its fields need `init` or `set` accessors (a property without one isn't a field);
- can't contain itself, directly or through another object (`ARN0022`);
- needs a name no other plain object in the model has, since generated front-end types are named after it (`ARN0022`);
- takes no `[Display]` on the class (`ARN0030`): label the fields that hold it, and its own fields;
- takes no `[Localized]` or `[Invariant]` on its fields (`ARN0021`): they belong to the field that holds the object.

Fields inside a plain object or a component can't be `[Filterable]`, `[Sortable]`, `[Searchable]`, `[Unique]`, or `[PersonalData]`, or have a `[Visibility]`. In a list of plain objects, the build reads only the items' editor attributes, `[Stega]`, `[RenamedFrom]`, `[Retired]`, and localization: query, constraint, visibility, and permission attributes there are dropped without a diagnostic.

## Type attributes

Content types are classes or records with a public or internal parameterless constructor (`ARN0016`). Each has exactly one of `[Page]`, `[Entry]`, `[Component]`, or `[Asset]`, and implements the matching interface (`ARN0011`).

| Attribute | On | What it does |
|---|---|---|
| `[Page("key", Plural = …)]` | A type implementing `IPage<Self>` | A routable content type. `Plural` names its GraphQL listing (`people` for `person`); the default is an English plural of the key. |
| `[Entry("key", Plural = …)]` | A type implementing `IEntry`, not `IPage` or an asset interface | A content type without a route. Implement `ITerm<Self>` instead of `IEntry` for a taxonomy term with a built-in `parent` reference. |
| `[Component("key", Standalone = …, Plural = …)]` | A type implementing `IComponent`, not `IEntry` | A component type. With `Standalone = true` it can also exist as a shared entry. |
| `[Asset("key", Plural = …)]` | A type implementing exactly one of `IImage`, `IVideo`, `IAudio`, or `IFile` | An asset type: an entry whose content is a file. It has exactly one `AssetBlob` field, `Blob`, conventionally `[Invariant] public AssetBlob? Blob { get; init; }`. The built-in `Image`, `Video`, `Audio`, and `File` cover the common case. |
| `[Singleton]`, `[Singleton(Key = "…")]` | Entry and page types | One entry per site, which can't be deleted. With `Key`, one per site and value of that field, which must be a required, invariant text field (`ARN0026`). |
| `[Localized]` | Entry, page, and asset types, standalone component types | Its fields are localized unless marked `[Invariant]`. Not on an embedded component type (`ARN0021`). |
| `[Display("Name", Description = …)]` | Content, component, and asset types | The type's label and help text in the admin. `Group`, `Order`, and `Placeholder` belong on fields (`ARN0030`). |
| `[ChildTypes<T1, …>]` | Tree pages | The page types that can be its children (up to 4 per attribute; the attribute can repeat). A marker interface expands to every page type implementing it. Without tree rules, any page can be a child. |
| `[ParentTypes<T1, …>]` | Tree pages | The page types it can be a child of, likewise. |
| `[LeafPage]` | Pages | Takes no children. Not with `[ChildTypes<…>]` (`ARN0010`). |
| `[AllowedIn<TSite, …>]` | Entry, page, and asset types | The sites its entries can belong to. Without it, every site. |
| `[Visibility("group", …)]` | Entry, page, and asset types | The least restricted visibility its entries can have: `Visibility.SignedIn` or declared visibility groups. An entry narrows it, never widens it. Not on a component type (`ARN0036`). |
| `[WriteMode]` | Entry and page types | The admin opens its entries in write mode: one document laid out from the fields' order, with fields that have a `Group` as chips under the title. Changes no storage, API, or plan. See [Turn on write mode](aronia:$write-mode). Needs a text, rich-text, or component-list field outside a group (`ARN0039`). |
| `[RenamedFrom("oldKey")]` | Content, component, and asset types | The type's earlier key. See [Schema migrations](aronia:$schema-migrations). |
| `[Retired]` | Content, component, and asset types | The type is retired: its data stays, read-only and deprecated, until the type is removed. |

Tree rules name tree pages only, and only a page with a tree route takes them (`ARN0005`, `ARN0010`). See [Pages and routes](aronia:$routes).

### Model and site attributes

| Attribute | On | What it does |
|---|---|---|
| `[Site("id", "en", …, UrlStrategy = …, FallbackRouting = …, FieldFallback = …)]` | A top-level partial class implementing `ISite` | Declares a site and its locales; the first is the default (`ARN0017`). The ID never changes. Hostnames and preview addresses come from [configuration](aronia:$configuration). See [Sites](aronia:$sites). |
| `[Display("Name")]` | A site class | The site's label, the name the admin shows for it (its site switcher, Settings → Sites). Only `Name` (`ARN0030`); a `Labels.{language}.resx` file translates it under the key `site:{id}`. Without it, the admin names the site by its origin's host, else its ID. |
| `[Fallback("nb-NO", "nb", "en")]` | A site class | A locale's fallback chain. Without one, a locale falls back to the site's default locale. |
| `[ImagePreset("name", Width = …, Height = …, Fit = …, Formats = […])]` | The `IContentModel` class | A named image preset, requested in `select` as `hero:card`. See [Media and image transforms](aronia:$media). |
| `[assembly: VisibilityGroup("members", Label = …, Description = …, RenamedFrom = […])]` | The model assembly | Declares a visibility group that `[Visibility]` and read tokens can name. `public`, `signedIn`, and `nobody` are reserved (`ARN0036`). |
| `[EnumKey("csharp")]` | An enum member | The member's key, when its camelCase name isn't the one to store. |
| `[RenamedFrom("oldKey")]`, `[Display("Name")]` | An enum member | The member's earlier key, and its label (only `Name`; `ARN0030`). |

## Field attributes

"Build" means the source generator reports misuse as an error when the model compiles. "Publish" means the rule is checked when a publish is validated: a draft write returns it as a warning, and the publish is refused.

| Attribute | Applies to | Enforced | Misuse |
|---|---|---|---|
| `required` (C# keyword) | Any field but a list of plain objects | Publish | `ARN0001` on a list of objects |
| `[Title]` | One text field per type | Names the entry everywhere (`sys.title`, pickers, search with weight A, sorting by `title`) | `ARN0014` |
| `[MaxLength(n)]`, `[MinLength(n)]` | Text, and lists of text (each item) | Publish, counted in text elements | `ARN0013` |
| `[Pattern("regex")]` | Text, and lists of text (each item) | Publish | `ARN0013`, also for an invalid expression |
| `[Range(min, max)]` | Numbers, decimals, and lists of them (each item), inclusive | Publish | `ARN0013` |
| `[MaxItems(n)]` | `Refs<T>`, `Components<T>`, lists of primitives, and lists of plain objects | Publish | `ARN0013` |
| `[Format(TextFormats.Email)]` (`Url`, `Color`) | Text, and lists of text | Publish; the admin picks its input by it | `ARN0030` |
| `[Unique]` | Text, number, date, decimal, enum, and slug fields directly on an entry type | Publish, per site, type, and locale among live entries, under the publish lock | `ARN0013` |
| `[RichText(Allow = RichTextFeatures.…)]` | Rich text | Every write: nodes and marks outside the set are refused | `ARN0013` |
| `[AllowComponents<T1, …>]` | `Component<T>`, `Components<T>`, rich text | Every write: an explicit set of up to 6 component types, for types that share no interface | `ARN0006` |
| `[Localized]` | Fields of entry, page, asset, and standalone component types | Storage: one value per locale | `ARN0021` |
| `[Invariant]` | The same | Storage: one value for all locales | `ARN0021` |
| `[Filterable]` | Text, number, boolean, date, time, instant, slug, decimal, enum, reference, asset, and list fields directly on an entry type | The [schema plan](aronia:$schema-migrations) creates an index; [queries](aronia:$query-api) can filter on it | `ARN0007` |
| `[Sortable]` | Text, number, boolean, date, time, instant, slug, decimal, and enum fields directly on an entry type | The schema plan creates an index; queries can sort on it (not on a decimal) | `ARN0007` |
| `[Searchable(SearchWeight.B)]` | Text, slug, and rich-text fields directly on an entry type | Part of the entry's [full-text search](aronia:$search) document, with weight A to D (default B) | `ARN0007` |
| `[Computed]` | A public get-only property of an entry, page, or asset type: text, a number, `bool`, `decimal`, a date, time, or instant, an enum or a `Slug`, or a list of them | Computed from the fields when the entry is published, stored with it, and returned like an ordinary public field. It is not restricted by the visibility of the fields it derives from, and `[Visibility]` on a computed property is refused (`ARN0036`). Derive it only from fields the intended readers may see, or narrow the entry's visibility | `ARN0025` |
| `[RenamedFrom("oldKey")]` | Any field | Schema plan: a rename, with the old key served as a deprecated alias | |
| `[Retired]` | Any field | Schema plan: the field stays readable and becomes read-only until it is removed | |
| `[Visibility("group", …)]` | Nullable fields and lists directly on an entry type; not the title or a field the route uses | Query API reads: a reader it doesn't admit gets the entry without the field, and it isn't indexed for search. `Visibility.Nobody` keeps a field for authoring only. Not on a computed property (computed values are public stored fields) | `ARN0036` |
| `[RequiresPermission<T>]` | Any field | Every write: changing the field needs the permission `T` (an `IPermission` type). See [Identity, access, and security](aronia:$security) | |
| `[PersonalData(Placeholder = …)]` | Fields directly on an entry type | `aronia sync pull --scrub` replaces the values; see [Environment sync](aronia:$sync) | `ARN0028`, `ARN0029` |
| `[Display("Label", Description = …, Group = …, Order = …, Placeholder = …)]` | Any field but a computed one | Admin only: label, help text, form section (a chip in write mode), order, and the hint an empty field shows. `Labels.{language}.resx` files translate the texts (a placeholder under `{type}.{field}:placeholder`) | `ARN0030`, `ARN0031`, `ARN0032` |
| `[MultiLine]` | Text | Admin only: a textarea | `ARN0030` |
| `[Hidden]` | Any field | Admin only: not shown; the API still reads and writes it | `ARN0030` on a computed property |
| `[ReadOnly]` | Any field | Admin only: shown read-only; the API still writes it | `ARN0030` on a computed property |
| `[Stega(false)]` | Text, rich text, and lists of text | Preview only: the values contain no stega marks, for text a front end compares or computes with | `ARN0033` |

`[Display]`, `[MaxLength]`, `[Range]`, and `[ReadOnly]` share their names with attributes in `System.ComponentModel` and `System.ComponentModel.DataAnnotations`. The generator reads only Aronia's. In a file that imports both namespaces, name Aronia's with an alias (`using DisplayAttribute = Aronia.DisplayAttribute;`).

## Diagnostics

The model's diagnostics come from the source generator in `Aronia.Abstractions` and run when the model project builds.

| ID | Severity | Meaning |
|---|---|---|
| `ARN0001` | Error | A property's type isn't a supported field type, a list is nullable or holds nullable items, or a list of plain objects is `required` or nullable. |
| `ARN0002` | Error | Two content types, or two sites, share a key. |
| `ARN0005` | Error | A tree rule (`[ChildTypes<…>]`, `[ParentTypes<…>]`, `[LeafPage]`) is on a type that isn't a page, or names a type that isn't a tree page. |
| `ARN0006` | Error | A component field allows no component types: no component type implements its interface, or `[AllowComponents<…>]` names a type that isn't a component assignable to the field's type. |
| `ARN0007` | Error | `[Filterable]`, `[Sortable]`, or `[Searchable]` is on a field whose kind has no index, or on a field inside a component or plain object. |
| `ARN0008` | Error | A key (type, field, enum member, or `Plural`) isn't valid: it starts with a lowercase letter and holds only letters and digits. |
| `ARN0009` | Error | A page's route pattern isn't supported. See [Pages and routes](aronia:$routes). |
| `ARN0010` | Error | A `[LeafPage]` also declares `[ChildTypes<…>]`, or a page that isn't a tree page declares tree rules. |
| `ARN0011` | Error | A type doesn't implement the interface its attribute needs, has more than one of `[Page]`, `[Entry]`, `[Component]`, and `[Asset]`, implements `ITerm<T>` without `[Entry]`, or declares an `AssetBlob` incorrectly. |
| `ARN0012` | Error | An optional field has no default the manifest can record: mark it `required`, make it nullable, or give it a constant initializer. |
| `ARN0013` | Error | A constraint doesn't apply to the field's kind, `[Unique]` is inside a component or plain object, or a `[Pattern]` isn't a valid regular expression. |
| `ARN0014` | Error | `[Title]` is on a field that isn't text, on more than one field, or on a property that isn't a field (a computed or get-only one). |
| `ARN0015` | Error | A field uses a reserved key: `slug` on a page, `id` on an entry type or a standalone component, `parent` on a term type. |
| `ARN0016` | Error | A content type has no accessible parameterless constructor, or is abstract, static, or generic. |
| `ARN0017` | Error | A site declaration is invalid: its ID, locales, URL strategy, or fallbacks, or the class isn't a top-level partial `ISite`. |
| `ARN0018` | Warning | The assembly declares content types but no content model class, so no manifest is written. |
| `ARN0019` | Error | The assembly declares more than one content model class. |
| `ARN0020` | Error | A reference's target is a component type, or no type in the model is or implements it. |
| `ARN0021` | Error | `[Localized]` or `[Invariant]` doesn't apply: on an embedded component type or its fields, on a plain object's fields, or both on one field. |
| `ARN0022` | Error | A plain object type contains itself, can't be constructed, or shares its name with another plain object. |
| `ARN0023` | Warning | A field is a `JsonElement`. |
| `ARN0024` | Error | An enum can't be a field: `[Flags]`, no members, two members with one value, or another enum in the model has its name. |
| `ARN0025` | Error | A `[Computed]` property isn't public and get-only, isn't on an entry type, isn't a primitive or a list of them, or its key is a field's. |
| `ARN0026` | Error | `[Singleton]` is on a type that isn't an entry or page type, or its `Key` doesn't name a required, invariant text field. |
| `ARN0027` | Error | A generated name is taken: two interfaces share a C# name, or a GraphQL name the schema derives would name two things. See [GraphQL](aronia:$graphql). |
| `ARN0028` | Error | `[PersonalData]` is on a field inside a component or plain object. |
| `ARN0029` | Error | Scrubbing couldn't give a `[PersonalData]` field a value that publishes. |
| `ARN0030` | Error | An editor attribute (`[Display]`, `[MultiLine]`, `[Format]`, `[Hidden]`, `[ReadOnly]`) doesn't apply where it is, or a `[Display]` text is empty. On a site class `[Display]` takes only `Name`. |
| `ARN0031` | Error | A `Labels.{language}.resx` file is invalid: a key the model doesn't have, a key twice, an empty text, an entry without a name or a string value, two files for one language, a file name that isn't a language code, or a file that isn't valid `.resx`. |
| `ARN0032` | Warning | A labels file doesn't translate every `[Display]` text; the default text shows instead. |
| `ARN0033` | Error | `[Stega]` is on a field that is never marked. |
| `ARN0036` | Error | A `[Visibility]` or `[assembly: VisibilityGroup]` is invalid: an undeclared group, `public`, `signedIn` with groups, on a component or nested field, on a non-nullable field, on the title or a route field, on a computed property, `nobody` with other names, a group declared twice, or a group renamed from a name still declared. |
| `ARN0037` | Info | A page or entry type, or a standalone component type, has no `[Title]` field. Singletons and assets aren't reported. |
| `ARN0039` | Error | `[WriteMode]` doesn't apply: on a component or asset type or a plain object, or on a type with no text, rich-text, or component-list field outside a group (every such field grouped, hidden, or retired). |

The same generator reports `ARN0101`–`ARN0104` (errors) for a host that declares custom operations: an operation with no handler or more than one, two operations with one name, or an `[Operation]` that doesn't implement `IOperation<TResult>`.

Three more come with the packages that read the model rather than with the model itself:

| ID | Severity | Package | Meaning |
|---|---|---|---|
| `ARN0034` | Warning | `Aronia.Razor` | No `PageTemplate<T>` renders a page type, or no `ComponentView<T>` a component type. `[assembly: WithoutView(typeof(T))]` silences one. |
| `ARN0035` | Error | `Aronia.Razor` | A path in an `[Include]` on a template or component view names no reference of the type, or goes more than three references deep. |
| `ARN0038` | Error | `Aronia.Abstractions` (`Aronia.Reading`) | A `Site.Query<T>()` filters on a field that isn't `[Filterable]`, sorts on one that isn't `[Sortable]` or is a decimal, counts by one that isn't `[Filterable]` or isn't a reference, list, enum, or boolean (`CountByAsync`), or uses an operator the field's kind doesn't take. A system field named by a constant (`OrderBy("publishedAt")`) is checked too. |

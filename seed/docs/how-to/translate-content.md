This guide shows how to add another language to an entry, translate its fields in the admin or through the API, and publish the translation. If you just need to understand locales, variants, and fallback, read [Localization](aronia:$localization).

You need:

- A locale that the entry's site lists in `[Site]`. The first locale is the default. See [Pages and routes](aronia:$routes#locale-url-strategies) for locale codes and `UrlStrategy`.
- A role or token with write permission for the entry, and for every locale you write when a change adds or removes items in a matched list (see [Matched lists and translator grants](#matched-lists-and-translator-grants)).
- `content.publish` and whatever approval the site requires to publish, if you publish the translation (see [Drafts and changesets](aronia:$changesets)).

## Add a locale to an entry

A variant is created by the first write in its locale, or explicitly with `entries.addLocale`. It starts empty (apart from values a field carried before it was localized, which it keeps) or as a copy of another locale's current values (`from`), with optional first values, as a draft: nothing is published. A copy leaves out fields you don't have the [permission](aronia:$permissions) to set, and computed and retired fields; a `fieldNotCopied` warning names each permission-denied one.

```sh
dotnet aronia locale add /about nb --from en     # the nb variant, copied from en
dotnet aronia set /about heading="Om oss" --locale nb
dotnet aronia publish /about --locale nb
```

The same operation is `add_locale` over [MCP](aronia:$mcp-tools) and `POST /api/authoring/v1/entries/{entry}/locales` over the [Authoring API](aronia:$authoring-api). The locale must be one of the entry's site's locales (or, for a shared entry with no site, one of any site's locales). It is refused for a type without localized fields (`notSupported`) and for a locale the entry already has (`variantExists`), and its `fields` can contain only localized fields.

Reads and writes target one locale at a time using `--locale` in the CLI or `locale` in an operation's input, or the site's default locale when none is given. A read combines the invariant part with the locale's variant, and `sys.locales` lists the variants the entry has. A write routes each field to the part that holds it, so one patch can change both.

## Translate in the admin

The bottom bar in the [admin](aronia:$admin) includes a language menu while an entry is open (on phones, inside the "…" menu). Existing variants appear in site order with their status under **Languages**; missing locales appear under **Not translated yet** with **Add {language}**. New variants start empty or copied from an existing locale (invariant fields stay shared) in your active draft or request.

**Translate** (beside Browse and Edit in the bar) opens the form on the stage with a reference locale displayed read-only beside each localized field. Use **Compare with** to change the reference locale. The admin remembers your last compare locale per tab if the entry has it (otherwise falling back to the site's default locale, the last locale opened for that entry, or the first other variant).

Each field shows a **Copy** button to pull the reference value across, or displays "Same as current" or "Not in {language}". Components, plain objects, and lists align item by item; components inside rich text do not show a side-by-side reference, and invariant fields are not duplicated.

### Matched lists and translator grants

In a [matched list](aronia:$content-model#matched-lists) (such as form inputs), adding or reordering an item updates every language. Empty text fields display another language's text as a hint, and the language menu flags languages with missing text. Removing an item prompts for confirmation if other languages have text in it.

The removal toast offers **Undo**, which restores the item and its texts across every language in one save while keeping later edits to other items. If a language's prior version is gone, the item restores empty there with a notice. Dismissing the toast, removing another item, or leaving the field clears the undo option.

When publishing a matched list, pick languages as usual; incomplete languages note what is missing. Requesting approval or scheduling includes every language with a draft, flags incomplete ones, and lets you remove them on the request page.

To restrict a translator to specific languages, scope their grant with locales (`--grant editor,locales=nb|nb-NO` via `dotnet aronia users set-roles`, or `Locales` in [`Aronia:Access:Grants`](aronia:$configuration)). Locale-scoped grants allow editing only those variants and never cover the invariant part, tree placement, moves, or deletes.

## Publish the translation

`entries.publish` publishes the invariant part and every variant with unpublished changes. `locales` picks variants (`[]` publishes the invariant part alone), and `invariant: false` excludes the invariant draft. `entries.validate` takes the same `locales` and `invariant` for the first entry. `publishUntilLocales` chooses which parts an end time set with that publish applies to (`[]` means the whole entry, its invariant part). `entries.unpublish` takes `locales` too, to take some variants offline. Unpublishing a part keeps its values as a draft, so publishing it again brings it back.

In the admin, the publish dialog ticks only the language you have open, and you tick the other languages that go with it. Shared fields go with any ticked language, and alone when you tick none. See [The entry editor](aronia:$admin-editor#publish).

A [changeset](aronia:$changesets) holds drafts per part. `changesets.addEntry` forks the parts named in `parts` (`invariant` and locale codes), so a translation can go into its own changeset and be reviewed and published together, while other work on the entry stays in the shared draft or another changeset. `entries.addLocale` takes `changeset` to start the variant there.

A tree page can be published in a locale only where its parent is live in that locale. Publishing a page's `nb` variant under a parent that is live only in `en` fails with `parentNotLive`: publish the parent's `nb` variant first, or in the same changeset.

## Check that it works

- In the admin, the language appears under **Languages** with its status, and the entry's `sys.locales` lists the variant.
- Read the entry in the locale, for example `dotnet aronia get /about --locale nb`, and check the translated values.
- Open the page at its localized URL (see [Locale URL strategies](aronia:$routes#locale-url-strategies)) or preview it. If the page is not live in that locale, the URL falls back as described in [What reads return](aronia:$localization#what-reads-return).

The admin at `/admin` is where you write, review, and publish a site's content. Start by signing in, choosing where your edits go, and opening a page from the **Site** tab. This guide covers the parts of the window and the words the admin uses.

The screenshots in these guides come from the admin running on demo content and are recaptured for each release. Hover over a pin to see what it marks, or expand any screenshot for a closer look.

## Words in the admin

Three words recur in this guide and in the admin itself:

| In the admin | In the CLI, API, and MCP | Meaning |
|---|---|---|
| The draft | The shared draft | Unpublished edits shared by everyone working on the site. |
| A request | A changeset | A group of edits reviewed, scheduled, or published together. |
| A checkpoint | A checkpoint | A saved copy of an entry's edits in its history, which you can inspect and restore. |

History records a checkpoint the first time you edit in each 10-minute window, on **Save version**, when you request approval, and when edits are discarded. See [Autosave and history](aronia:$admin-editor#autosave-and-history) and [Drafts and changesets](aronia:$changesets).

## Finding your way around

The admin window has three fixed regions:

- The **panel** on the left lets you pick what to work on.
- The **stage** displays the active item, such as a live site page, an entry list, or a section like People.
- The **bar** at the bottom shows where you are, where edits are saved, and the primary action (such as **Publish…**).

:::adminShot{shot=home pins="sections workingIn search"}
1. **Panel:** switches between Site, Today, and Assistant. The bottom links to Forms (when `Aronia.Forms` is installed), Statistics, People, System, and your settings.
2. **Edits go to:** selects whether edits save to the shared draft or to a request.
3. **Site tab:** the quick search box and the site's page tree.
:::

`/admin` opens the site's home page. On your first visit, the panel opens to **Today**; after that, it remembers the last tab and whether the panel was open or collapsed. Below 1180 px width and on phones, the panel overlays the page until you select an item.

Navigation shows only sections your role can access. **Assistant** requires [the assistant](aronia:$admin-assistant), [Forms](aronia:$forms) requires the forms package, [Statistics](aronia:$admin-statistics) requires its module, [People](aronia:$admin-people) requires `users.manage` or `tokens.manage`, and [System](aronia:$admin-system) requires `webhooks.manage`, `jobs.run`, `handlers.manage`, or `audit.read`.

Press `F6` to cycle focus between the panel, stage, bottom bar, and open field drawer, or `Shift+F6` to move backward.

### Find anything

The search box at the top of the **Site** tab searches pages, entries, requests, people, and sections. Press `Ctrl+K` (`⌘K` on macOS) from anywhere to focus it.

- Title matches rank above body matches; press Enter to open the top result.
- Paste a path or full URL to jump straight to that page.
- When empty, the box lists items you opened recently.
- If no item matches every word, partial matches appear instead.

People appear in results only if you have permission to manage them.

### Today

**Today** highlights what needs your attention and what you were working on. Empty sections are hidden.

| Section | What it lists |
|---|---|
| **Failed unpublishes** | Pages that failed to unpublish at their scheduled end time (shown if you can change the end time). |
| **Sent back to you** | Work an editor returned to you, along with their review comment. |
| **Waiting for you** | Requests you can approve, excluding requests you or your agent edited or submitted for approval. |
| **With an editor** | Your own requests awaiting approval or already approved, showing who can approve them. |
| **Continue writing** | Your unpublished drafts and open requests. |
| **In progress**, **Scheduled**, **Recently published** | Active team work, upcoming scheduled publishes, and recent publishes. |

Below these sections, **Today** shows up to four [Statistics findings](aronia:$admin-statistics#to-do) (when the module is enabled) and a link to all requests.

## Where your edits go

**Edits go to** in the bottom bar shows where your changes are saved. It defaults to **Draft**. Select an open request or click **New request…** to save all edits in that browser tab, including moves and deletions, into that request. The bar shows a teal edge while you work inside a request.

Once approval is requested, only entries already in the request continue saving to it; editing another entry saves to the shared draft. To add another entry to the request, use [Add an entry…](aronia:$admin-review#change-what-is-in-a-request) on the request's page.

When a request you are working in is scheduled or published, your tab returns to **Draft**. If someone else closes it, a banner above the bar notifies you and offers **Back to draft**.

## Several sites

When a host serves [multiple sites](aronia:$sites), the switcher in the **Site** tab lists each site by its localized label, host, or ID. If you have access to more than one site, **All sites** also appears. Your selection is remembered per browser tab.

Each site displays its favicon from `/favicon.ico` (falling back to `/favicon.svg`, or the site's initials on a colored badge).

**Today**, the requests list, and search scope to the selected site, or cover all readable sites under **All sites**. Media, People, System, and individual request pages always span all sites. A single request can touch multiple sites, and the requests list names every site it affects.

Pages, menus, and site settings belong to one site. Under **All sites**, each site appears as a card showing its root page and pending review count, while the panel lists only media and cross-site types such as authors.

Creating an entry of a type restricted with `[AllowedIn]` assigns it to its allowed site automatically, or uses your selected site (or prompts you) when multiple sites are allowed. **Create new…** on a reference field lists only valid target types.

Entries preview at their own site's preview URL; shared entries preview on a page that uses them. If your grants are scoped to one site and do not cover shared entries, those entries open read-only as **Shared across sites**.

## Your settings

Click your avatar at the bottom of the panel to open **Settings** or **Sign out**. Settings controls your language, passkeys, and connected apps. Your language applies to the admin UI, sign-in pages, and notification emails.

## The rest of the admin

- [Pages and entries](aronia:$admin-content): the page tree, entry lists, and redirects.
- [The entry editor](aronia:$admin-editor): writing, saving, publishing, and version history.
- [Editing together](aronia:$admin-together): presence, field claims, live updates, and edit leases.
- [Browse and edit on the page](aronia:$admin-preview): editing directly on the live site preview.
- [Requests and review](aronia:$admin-review): requesting approval, comparing changes, and scheduling.
- [The media library](aronia:$admin-media): images and files.
- [People](aronia:$admin-people), [Statistics](aronia:$admin-statistics), and [System](aronia:$admin-system).
- [The assistant](aronia:$admin-assistant): describe a change and let the assistant draft it.

## Languages and accessibility

The admin interface, sign-in pages, and approval pages ship in **English** (`en`), **Norwegian Bokmål** (`nb`), **Danish** (`da`), **Swedish** (`sv`), **German** (`de`), and **French** (`fr`), and are tested against **WCAG 2.2 AA**. Choose your language in **Settings**.

## For developers

The admin is added to an ASP.NET Core host with `cms.AddAdmin()` from `Aronia.Admin`. It uses the same [Authoring API](aronia:$apis) as the [CLI](aronia:$cli) and [MCP](aronia:$agents), with previews reading through the Query API under a preview token, so every action runs through the same permissions, validation, and approval rules. For desktop developer tooling over the same API, see [Aronia DevTools](aronia:$devtools).

The developer details behind what editors see are in [Field types](aronia:$field-types) (form attributes, computed properties, and label files), [Live preview and click-to-edit](aronia:$preview) (the preview stream, stega marks, and comparison colors), [Authoring API](aronia:$authoring-api#presence-and-live-stream) (presence, the live stream, and edit leases), and [Configuration](aronia:$configuration#platform-surfaces) (`Aronia:Live`, `Aronia:Leases`, and `Aronia:History`).

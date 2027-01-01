Open `/admin` to write, review, and publish a site's content. Sign in, choose where your edits go, and open a page from the **Site** tab.

The screenshots show demo content and are recaptured for each release. Hover over a pin to see what it marks, or expand any screenshot for a closer look.

## Words in the admin

The admin uses three core terms:

| In the admin | In the CLI, API, and MCP | Meaning |
|---|---|---|
| The draft | The shared draft | Unpublished edits shared by everyone working on the site. |
| A request | A changeset | A group of edits reviewed, scheduled, or published together. |
| A checkpoint | A checkpoint | A saved copy of an entry's edits in its history that you can inspect and restore. |

History records a checkpoint the first time you edit in each 10-minute window. It also saves one when you click **Save version**, request approval, or discard edits. See [Autosave and history](aronia:$admin-editor#autosave-and-history) and [Drafts and changesets](aronia:$changesets).

## Finding your way around

The admin window has three fixed regions:

- The **panel** on the left lets you pick what to work on.
- The **stage** displays the active item, such as a live site page, an entry list, or a section like People.
- The **bar** at the bottom shows where you are, where edits save, and the primary action, such as **Publish…**.

:::adminShot{shot=home pins="sections workingIn search"}
1. **Panel.** Switches between Site, Today, and Assistant. The bottom links to Forms when `Aronia.Forms` is installed, as well as Statistics, People, System, and your settings.
2. **Edits go to.** Chooses whether your edits save to the shared draft or to a request.
3. **Site tab.** Holds the quick search box and the site's page tree.
:::

`/admin` opens the site's home page. On your first visit, the panel opens to **Today**. After that, it remembers your last tab and whether the panel was open or collapsed. Below 1180 px width and on phones, the panel overlays the page until you select an item.

Navigation shows only sections your role can access:

- **Assistant** appears when [the assistant](aronia:$admin-assistant) is enabled.
- [Forms](aronia:$forms) appears when the forms package is installed.
- [Statistics](aronia:$admin-statistics) appears when the statistics module is enabled.
- [People](aronia:$admin-people) requires the `users.manage` or `tokens.manage` permission.
- [System](aronia:$admin-system) requires `webhooks.manage`, `jobs.run`, `handlers.manage`, or `audit.read`.

Press `F6` to cycle focus between the panel, stage, bottom bar, and open field drawer, or `Shift+F6` to move backward.

### Find anything

The search box at the top of the **Site** tab searches pages, entries, requests, people, and sections. Press `Ctrl+K`, or `⌘K` on macOS, from anywhere to focus it.

- Title matches rank above body matches. Press Enter to open the top result.
- Paste a path or full URL to jump straight to that page.
- When the box is empty, it lists items you opened recently.
- If no item matches every word, partial matches appear instead.

People appear in results only if you have permission to manage them.

### Today

**Today** highlights what needs your attention and what you were working on. Empty sections are hidden.

| Section | What it lists |
|---|---|
| **Failed unpublishes** | Pages that failed to unpublish at their scheduled end time. Shown only if you can change the end time. |
| **Sent back to you** | Work an editor returned to you, along with their review comment. |
| **Waiting for you** | Requests you can approve, excluding requests you or your agent edited or submitted for approval. |
| **With an editor** | Your own requests awaiting approval or already approved, showing who can approve them. |
| **Continue writing** | Your unpublished drafts and open requests. |
| **In progress**, **Scheduled**, **Recently published** | Active team work, upcoming scheduled publishes, and recent publishes. |

Below these sections, **Today** shows up to four [Statistics findings](aronia:$admin-statistics#to-do) when the module is enabled, plus a link to all requests.

## Where your edits go

**Edits go to** in the bottom bar shows where your changes save. It defaults to **Draft**. Select an open request or click **New request…** to save all edits in that browser tab, including moves and deletions, into that request. The bar shows a teal edge while you work inside a request.

Once you request approval, only entries already in the request keep saving to it. Editing any other entry saves to the shared draft. To add another entry to the request, use [Add an entry…](aronia:$admin-review#change-what-is-in-a-request) on the request's page.

When a request you are working in is scheduled or published, your tab returns to **Draft**. If someone else closes it, a banner above the bar notifies you and offers **Back to draft**.

## Several sites

When a host serves [multiple sites](aronia:$sites), the switcher in the **Site** tab lists each site by its localized label, host, or ID. If you have access to more than one site, **All sites** also appears. The admin remembers your selection per browser tab.

Each site shows its favicon from `/favicon.ico`. If that file is missing, it falls back to `/favicon.svg` or the site's initials on a colored badge.

**Today**, the requests list, and search show only the selected site. Under **All sites**, they cover every site you can read. Media, People, System, and individual request pages always span all sites. A single request can touch multiple sites, and the requests list names every site it affects.

Pages, menus, and site settings belong to one site. Under **All sites**, each site appears as a card with its root page and pending review count. The panel lists only media and cross-site types, such as authors.

When a content type is restricted to one site with `[AllowedIn]`, new entries go to that site automatically. When multiple sites are allowed, the admin uses your selected site or asks you to pick one. **Create new…** on a reference field lists only valid target types.

Entries preview at their own site's preview URL. Shared entries preview on a page that uses them. If your access grants cover only one site and not shared entries, those entries open read-only with the **Shared across sites** label.

## Your settings

Click your avatar at the bottom of the panel to open **Settings** or **Sign out**. Settings controls your language, passkeys, and connected apps. Your language applies to the admin UI, sign-in pages, and notification emails.

## The rest of the admin

| Guide | What you can do |
|---|---|
| [Pages and entries](aronia:$admin-content) | Navigate the page tree, browse entry lists, and manage redirects. |
| [The entry editor](aronia:$admin-editor) | Write content, save drafts, publish, and inspect version history. |
| [Editing together](aronia:$admin-together) | See who else is editing, claim fields, get live updates, and manage edit leases. |
| [Browse and edit on the page](aronia:$admin-preview) | Edit fields directly on the live site preview. |
| [Requests and review](aronia:$admin-review) | Request approval, compare changes, and schedule publishes. |
| [The media library](aronia:$admin-media) | Upload and organize images and files. |
| [People](aronia:$admin-people), [Statistics](aronia:$admin-statistics), and [System](aronia:$admin-system) | Manage users, review site statistics, and run system tasks. |
| [The assistant](aronia:$admin-assistant) | Describe a change and let the assistant draft it. |

## Languages and accessibility

The admin interface, sign-in pages, and approval pages ship in English (`en`), Norwegian Bokmål (`nb`), Danish (`da`), Swedish (`sv`), German (`de`), and French (`fr`). They are tested against WCAG 2.2 AA. Choose your language in **Settings**.

## For developers

Add the admin to an ASP.NET Core host with `cms.AddAdmin()` from `Aronia.Admin`. It uses the same [Authoring API](aronia:$apis) as the [CLI](aronia:$cli) and [MCP](aronia:$agents). Previews read through the Query API under a preview token. Every action runs through the same permissions, validation, and approval rules. For desktop developer tooling over the same API, see [Aronia DevTools](aronia:$devtools).

For the developer details behind what editors see, read these references:

- [Field types](aronia:$field-types) for form attributes, computed properties, and label files.
- [Live preview and click-to-edit](aronia:$preview) for the preview stream, stega marks, and comparison colors.
- [Authoring API](aronia:$authoring-api#presence-and-live-stream) for presence, the live stream, and edit leases.
- [Configuration](aronia:$configuration#platform-surfaces) for `Aronia:Live`, `Aronia:Leases`, and `Aronia:History`.

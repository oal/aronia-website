Aronia ships a built-in editorial interface at `/admin` via `Aronia.Admin` (`cms.AddAdmin()`). It uses the same [Authoring API](aronia:$apis) as the [CLI](aronia:$cli) and [MCP](aronia:$agents), except previews, which read through the Query API under a preview token. Every click goes through the same permissions, validation, and approval checks. Developers can use [Aronia DevTools](aronia:$devtools) against the same Authoring API from the desktop.

The screenshots in these pages come from the admin running on demonstration content and are recaptured with every Aronia release. Hover over a number to see what it refers to, or expand a screenshot for a closer look.

## Finding your way around

The window has three parts, in the same place on every page:

- The **panel** on the left is where you pick what to work on.
- The **stage** shows the thing itself: a page on the real site, a list, or a section such as People.
- The **bar** at the foot says where you are and where your edits go. It also has the main action, such as **Publish…**.

:::adminShot{shot=home pins="sections workingIn search"}
1. **Panel:** its tabs are Site, Today, and Assistant. Its foot leads to Forms (when the host has the forms package), Statistics, People, System, and your own settings.
2. **Edits go to:** choose whether your edits go to the draft or into a request.
3. **Site tab:** the box that finds anything, and the site's pages.
:::

`/admin` opens the site's first page. On your first visit, the panel shows **Today**. After that, it shows the tab you left, and stays open or closed as you left it. In a window narrower than 1180 px, and on a phone, it lies over the page until you pick something.

You see only what your role lets you use. The **Assistant** tab needs a host with [the assistant](aronia:$admin-assistant). [Forms](aronia:$forms) needs the forms package. [Statistics](aronia:$admin-statistics) needs its module. [People](aronia:$admin-people) needs `users.manage` or `tokens.manage`. [System](aronia:$admin-system) needs `webhooks.manage`, `jobs.run`, `handlers.manage`, or `audit.read`.

Press `F6` to go from the panel to the page, the bar, and the drawer with an entry's fields when it is open, and `Shift+F6` to go back.

### Find anything

The box at the top of the **Site** tab finds pages, other entries, requests, people, and sections. Press `Ctrl+K`, or `⌘K` on a Mac, to go to it from anywhere.

- Matches in a title come before matches in a text. Enter opens the best match.
- Paste a path or a full URL to open the page at that address.
- Before you type, it lists what you opened lately.
- If nothing has all your words, it shows what has some of them.

People show only if you may manage them.

### Today

**Today** lists what needs you now and what you were doing. A section with nothing in it is left out.

| Section | What it lists |
|---|---|
| **Failed unpublishes** | Pages that couldn't be taken off the site at their end time, if you may change that time. |
| **Sent back to you** | Your work that an editor sent back, with their comment. |
| **Waiting for you** | Requests you can approve. Those that you or your agent wrote in, and those you asked for approval of, are not here. |
| **With an editor** | Your own work that waits for approval or is approved, with the names of who can approve it. |
| **Continue writing** | Your unpublished edits and your open requests. |
| **In progress**, **Scheduled**, **Recently published** | What you and others are working on, what goes live next, and what went live. |

Below them are up to four [findings from Statistics](aronia:$admin-statistics#to-do), when the host has the module, and a link to all requests.

## Words in the admin

The admin uses two words of its own. The CLI, the API, and MCP use the other names for the same things.

| In the admin | In the CLI, the API, and MCP | What it is |
|---|---|---|
| The draft | The shared draft | Unpublished edits that everyone who works on the site shares. |
| A request | A changeset | Edits that are gathered to be approved, scheduled, or published together. |

[Drafts and changesets](aronia:$changesets) explains how both work.

## Where your edits go

**Edits go to** in the bar says where your writing is saved. It starts at **Draft**. Choose an open request there, or **New request…** to make one. Everything you then change in that browser tab goes into the request, including moves and deletions. The bar gets a teal edge while you work in a request.

Once approval of the request has been asked for, only the entries already in it take your edits there. If you open another entry and edit it, those edits go to the draft. To bring another entry in, choose [Add an entry…](aronia:$admin-review#change-what-is-in-a-request) on the request's page.

When a request you work in is scheduled or published, the tab goes back to the draft. If someone else closes it, a notice over the bar says what happened and offers **Back to draft**.

## Several sites

When the host serves [more than one site](aronia:$sites), the site switcher in the **Site** tab lists each site. A site is named by its label in the admin's language, else by its host, else by its id. If you can reach more than one site, you also see **All sites**. The choice is kept per browser tab.

Each site shows its favicon, loaded from `/favicon.ico` on the site's origin (falling back to `/favicon.svg`). If neither exists, the admin shows the site's initials on a colored background.

Today, the list of requests, and the search follow the selected site. Under **All sites**, they cover every site you can read. Media, People, System, and a request's own page always cover every site. A request can span sites, and the list names the sites each one touches.

Pages, menus, and site settings belong to one site. Under **All sites**, you choose a site from a card for each. The card shows the site's root page and how many requests wait for review. The panel then lists only media and the types whose entries can be shared across sites, such as authors.

A new entry of a type limited with `[AllowedIn]` goes to the one site it can belong to. When there are several, it goes to the site you have chosen, or the admin asks. A reference field's **Create new…** offers only types the entry can refer to.

An entry is previewed at its own site's preview address. A shared entry, such as an author, is previewed on a page that uses it. If your grants do not cover shared entries, for example a grant limited to one site, they open read-only as **Shared across sites**.

## Your settings

Your picture at the panel's foot opens **Settings** and **Sign out**. Settings has your language, your passkeys, and the apps connected to your account. Your language applies to the admin, the sign-in pages, and the emails you get.

## The rest of the admin

- [Pages and entries](aronia:$admin-content): the page tree, lists, and redirects.
- [The entry editor](aronia:$admin-editor): writing, saving, publishing, and history.
- [Editing together](aronia:$admin-together): presence, field claims, live updates, and edit leases.
- [Browse and edit on the page](aronia:$admin-preview): work on the site's own page.
- [Requests and review](aronia:$admin-review): ask for approval, review, and schedule.
- [The media library](aronia:$admin-media): pictures and files.
- [People](aronia:$admin-people), [Statistics](aronia:$admin-statistics), and [System](aronia:$admin-system).
- [The assistant](aronia:$admin-assistant): describe a change and let it do the work.

## Languages and accessibility

The admin interface and sign-in/approval pages ship in **English** (`en`), **Norwegian Bokmål** (`nb`), **Danish** (`da`), **Swedish** (`sv`), **German** (`de`), and **French** (`fr`) and are checked against **WCAG 2.2 AA**. You choose your language in **Settings**. Translate your own content model's `[Display]` labels by adding `Labels.{language}.resx` files to your model project; a computed value uses the same `{type}.{computed}` and `{type}.{computed}:description` keys. The source generator validates resource keys at compile time: an unknown key is `ARN0031` (an error), and a missing translation is the `ARN0032` warning.

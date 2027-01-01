While editors use the [admin UI](aronia:$admin), developers can use Aronia DevTools to inspect a running host's content, changesets, schema, jobs, event handlers, and webhooks in one desktop app. Written in C# with Avalonia and compiled to a native binary, it talks to the same [Authoring API](aronia:$apis) with the same permissions as the [CLI](aronia:$cli).

Download builds for Windows, macOS, and Linux from the [0.1.0-preview.1 release](https://github.com/oal/aronia-devtools/releases/tag/v0.1.0-preview.1). See [Run Aronia DevTools](aronia:$run-devtools) for installation, startup, and command-line arguments. The screenshots below use sample demo data rather than a real site.

## Find your way around the window

Press `Ctrl+O` to list the environments configured in the `aronia` CLI. DevTools shares the CLI's sign-ins and prompts you to sign in if needed. The top bar displays the active environment and changeset, and switches between Content, Changesets, Schema, Jobs, Event handlers, Webhooks, Redirects, Sync, Operations, and Project.

The Content view displays up to 20,000 entries for a content type, with a type sidebar, a query bar, and a data grid. Press `F1` to list all keyboard shortcuts, or `Ctrl+P` to run any command by name. On macOS, use `Cmd` instead of `Ctrl` and `Option` instead of `Alt`.

:::blogImage{picture=96ace2fb-d742-567c-9ae4-e3738d6c7103 caption="The Content view: a type sidebar, a query bar, and a grid with facet counts, histograms, and highlighted matches."}
:::

## Query the content

Start a query with the content type name, followed by filters and sort terms:

| Term | Matches entries |
|---|---|
| `harbour` | Whose title contains the word |
| `field:value` | Whose field matches the text, or any comma-separated value |
| `place:"Bergen, Norway",Oslo` | Same as above, using quotes to preserve spaces or commas |
| `author:<id>` | That reference the given entry ID at any depth |
| `words>1000`, `updatedAt>=2026-12` | Whose number or date satisfies the comparison |
| `has:field`, `no:field` | With or without a value in that field |
| `-term` | Excluding entries that match the term |
| `sort:field`, `sort:-field` | All matching entries sorted ascending or descending |

Press Tab to accept autocomplete suggestions, and Up on an empty or unmodified query bar to recall previous queries. Each column header displays its most common values or a histogram; click any value to filter by it. You can sort, resize, auto-fit, reorder, and hide columns, and DevTools remembers those settings per content type.

## Read and edit an entry

Press Space to open the selected entry in a drawer below or beside the grid. The drawer shows the entry's fields, raw JSON, references, and history. Following a reference adds it to your navigation trail, and `Alt+Left` steps back. The **Pages** tab beside **Types** (`Ctrl+Shift+P`) shows each site's page tree.

To edit a field, click it in the drawer, select it and press Enter, or press `F2` directly on a grid cell. Enter saves short text, numbers, dates, and choices. `Ctrl+S` saves all changes in the entry, including Markdown and JSON. `Shift+Enter` inserts a newline, and Escape closes the editor while keeping your draft marked **Unsaved**.

:::blogImage{picture=d31791e8-3ef4-5b1f-ade9-85d216597215 caption="An entry open in the drawer beside the grid, with its heading being edited. The save button names the changeset, and the status bar counts the unsaved entry."}
:::

Rich text opens as Markdown. If Markdown cannot represent the full value, the editor switches to JSON and explains why. References and images use pickers, and read-only fields explain why they cannot be edited.

On a local development or test host, saves go straight into your last used changeset (or a new **DevTools edits** changeset) without prompting. On any other host, a prompt asks which changeset to use; confirming takes a click, or typing the environment's name in production. That selection lasts until you switch changesets, sign in again, or go an hour without saving. Every save creates a draft in the changeset, so nothing goes live until you publish.

If someone else modified the same field, the editor shows both values side by side so you can pick one. Edits to other fields merge without conflict, and you can undo any save. DevTools warns you about unsaved text before switching changesets, changing hosts, or quitting. Unsaved edits stay in memory only, never on disk, and the status bar tracks the count.

## Find an entry

Press `Ctrl+F` in any view (except Project, where `Ctrl+F` searches the log) to open **Find an entry**. Enter an entry ID (with optional `:locale` or `@version`), a path such as `/docs/routes` or `docs:/en/routes`, a full URL, or text keywords. Results load 20 at a time with title, type, locale, status, path or ID, and matched snippet. Use arrow keys to navigate, Enter to open, and Escape to close.

:::blogImage{picture=16366a82-2313-535b-b63a-f23919f54bce caption="Find an entry searches by ID, path, URL, or keywords, showing each result's type, locale, status, address or ID, and matching text."}
:::

## See content as a changeset has it

Press `Ctrl+E` or click **No changeset** in the top bar to list active changesets, including those in review, approved, or scheduled. Selecting one switches the grid, drawer, queries, and references to that changeset's view, and displays its name and state in the top bar. Press `Ctrl+Shift+E` or click the close icon to leave it while keeping your query and scroll position.

| Mark | Meaning |
|---|---|
| `new here`, `changed here` | Created or modified in this changeset |
| `unpublished here`, `deleted here` | Scheduled to be unpublished or deleted when the changeset publishes |
| `here, shared draft` | Present in this changeset, with the displayed part coming from the shared draft |
| `shared draft` | Never published and not modified in this changeset; values come from the shared draft |

If the changeset is published, closed, or deleted while you view it, DevTools notifies you and returns to the base view. State refreshes on manual reload and when the window regains focus. New windows start without a changeset selected, suggesting your last used one and the one set by `aronia cs use`.

:::blogImage{picture=66ef5bc9-1385-5269-ae8c-64463dca6ccb caption="The article grid viewed through the Winter opening hours changeset. The drawer compares the draft heading with the published one."}
:::

Select multiple rows with Shift and arrow keys, by dragging, or with `Ctrl+A`. Toggle individual rows with `Ctrl+Space` or `Ctrl+click`. **Set a field** (`F2`) updates one field across up to 500 selected entries at once, showing a preview before writing. Markdown, JSON, and file fields are excluded from bulk edits.

## Run an operation

Open **Operations** (`Alt+0`) or use `Ctrl+P` to search every operation on the host by name or description. Operations that cannot run from DevTools appear with a reason.

The form lists required inputs first. Optional inputs appear as clickable pills to add to the payload. Because omitting a field, sending `null`, and sending an empty string are distinct in the API, each field has a menu to pick among them. Press `Ctrl+T` to load a host example, or `Ctrl+J` to view the full JSON payload.

:::blogImage{picture=306d4147-1f08-56a0-8b06-c92833203a7c caption="The generated form for entries.create. Required inputs come first, and Check runs the call as a dry run."}
:::

Press `Ctrl+Enter` to proceed. Read-only operations return immediately. Write operations run a server-side dry run first, displaying a review with the target environment, affected records, diffs, and anything the host could not simulate. Reviews expire after ten minutes; if one expires or content changes underneath it, click **Check again**. Editing inputs or switching environments clears the review.

:::blogImage{picture=7a789689-95a7-5d57-84ba-5951acc03e1e caption="A dry-run review for entries.update on the local development host: before and after fields, target, draft state, and buttons to run or edit."}
:::

Confirmation rules depend on the environment:

| Environment | Confirmation required |
|---|---|
| Local development or test | Enter or click, except destructive or unknown actions (delete, pull, push, adopt database) require a click |
| Remote development, test, or staging | Click |
| Production or unrecognized environment | Type the environment name, then click |

If a request times out or drops, the host may have already executed it. Click **Ask again** to retry with the same idempotency key so the host does not apply it twice; starting a fresh review creates a new call instead. Secrets such as new tokens are shown once with a copy button.

## Production and the other places

Production environments display a red border and a **production** badge around their name.

:::blogImage{picture=6b75f7fd-7dff-59b0-9f9c-2df8702d592f caption="A production environment shows its name and the word production inside a red frame."}
:::

The other top-bar views follow the same pattern. A filter bar searches loaded items, **Read more** loads the next page, and Space opens a record in the drawer.

| View | Drawer contents |
|---|---|
| Changesets | Field diffs, conflicts, and reviews; published changesets compare stored entry versions |
| Schema | Type fields; **About the list** shows upcoming deploy changes and potential data loss |
| Jobs | Schedule, recent runs, and errors |
| Event handlers | Pending events, latest error, and failures |
| Webhooks | Endpoint URL, filters, and delivery history |
| Sync | Content transfers between environments; **About the list** identifies the database |

In demo mode, Event handlers is labeled **Handlers**. Viewing jobs, event handlers, and webhooks requires admin sign-in rights; if a list reports missing rights, click **Sign in with admin rights**. That token can manage users, tokens, webhooks, and jobs, and is shared with the local `aronia` CLI. Approving a changeset requires a passkey, so DevTools opens the host's web page for that step.

Opening a redirect jumps to its target entry. Opening an entry from a changeset displays it in that changeset's context when supported by the host.

DevTools is a pure HTTP client of the Authoring API and never connects directly to a database. Permissions and audit logs behave identically to the CLI, and remote hosts work the same as local ones. Because it reuses the CLI's credential store, signing in once works for both.

## Work with the project on this machine

**Project** (`Alt+P`) works even without an open environment. Open a folder containing `aronia.json` with `Ctrl+Shift+O` or drag it onto the window. Opening a folder is read-only. Clicking **Start** runs the project's `aronia dev`, prompting once per folder before executing local code.

The log buffer holds up to 50,000 lines or 8 MB. Press `Ctrl+F` to search it and `F8` to jump to the first error. Build errors stay pinned at the top until you save a fix. **Check the setup** runs `aronia doctor` and shows copyable commands for any issues found.

:::blogImage{picture=3ec1add2-f902-52fe-90f8-1a5d9226fe5d caption="The Project view with the local project running, showing host and site addresses alongside the live log."}
:::

**Content** (`Ctrl+3`) lets you apply the seed or another plan file, export into the seed, or reset content on the project's open environment. Every action shows a dry-run review first. Exporting into the seed and resetting content are enabled only on local development or test hosts. A reset requires admin rights, deletes all content, and reapplies the seed while keeping users, sign-ins, and uploaded files.

Closing the window waits for any running plan, reset, or seed export to finish before stopping the project. Closing a second time cancels the wait. With an older CLI, the project may keep running if DevTools crashes, and the UI warns when that applies.

## Between environments

A push copies published content from one environment to another. Start it from Sync's actions or the command palette, either from or to the open environment. The review lists entries to send, entries skipped because they changed on the target, files to transfer, and whether the push publishes immediately or waits for approval. Stopping a push publishes nothing, and a subsequent push resumes from where it stopped. Pushes are blocked when both sides share a URL or database ID, or when either side is a restored copy.

:::blogImage{picture=0077109a-bbd0-51c6-a49f-04759829cd6d caption="A push from staging to local, reviewed before running: skipped entries, entries to send, and items the check cannot preview."}
:::

When a database was restored from another environment, a banner appears in every view. On non-production hosts, jobs, webhooks, email, embeddings, pulls, and file fetches stay disabled until you adopt the database. Production hosts keep outbound work running, but pushing remains disabled on any restored database until adopted. **Adopt database** in Sync claims the database for the current environment after reviewing what will be cleared. **Fetch files** downloads missing media for pulled content.

Run **Pull content from another environment** from the command palette (`Ctrl+P`) to pull published content from a configured source. After a dry-run review, it runs in stages and reports progress.

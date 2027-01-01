Aronia DevTools is a desktop app for developers who build and run an Aronia site. While editors use the [admin UI](aronia:$admin), developers use DevTools to inspect a running host's content, changesets, schema, jobs, event handlers, and webhooks in one place. Written in C# with Avalonia and compiled to a native binary, it talks to the same [Authoring API](aronia:$apis) with the same permissions as the [CLI](aronia:$cli).

Download a build from the release listed in [Run Aronia DevTools](aronia:$run-devtools), which also covers installation, startup, command-line arguments, and the steps for editing content and running operations. The screenshots below use sample demo data rather than a real site.

## Find your way around the window

Press `Ctrl+O` to list the environments configured in the `aronia` CLI. DevTools shares the CLI's sign-ins and prompts you to sign in if needed. The top bar displays the active environment and changeset, and switches between Content, Changesets, Schema, Jobs, Event handlers, Webhooks, Redirects, Sync, Operations, and Project.

The Content view displays up to 20,000 entries for a content type, with a type sidebar, a query bar, and a data grid. Press `F1` to list all keyboard shortcuts, or `Ctrl+P` to run any command by name. On macOS, use `Cmd` instead of `Ctrl` and `Option` instead of `Alt`.

:::blogImage{picture=96ace2fb-d742-567c-9ae4-e3738d6c7103 caption="The Content view: a type sidebar, a query bar, and a grid with facet counts, histograms, and highlighted matches."}
:::

Edits are saved as drafts in a changeset, never straight to live content. [Run Aronia DevTools](aronia:$run-devtools) walks through reading, editing, finding entries, running operations, and managing a project.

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

## See content as a changeset has it

When you select a changeset, the grid, drawer, queries, and references show that changeset's view. These marks show how each entry relates to it:

| Mark | Meaning |
|---|---|
| `new here`, `changed here` | Created or modified in this changeset |
| `unpublished here`, `deleted here` | Scheduled to be unpublished or deleted when the changeset publishes |
| `here, shared draft` | Present in this changeset, with the displayed part coming from the shared draft |
| `shared draft` | Never published and not modified in this changeset; values come from the shared draft |

State refreshes on manual reload and when the window regains focus. New windows start without a changeset selected, suggesting your last used one and the one set by `aronia cs use`. To switch to a changeset's view and back, see [View a changeset's content](aronia:$run-devtools#view-a-changeset-s-content).

:::blogImage{picture=66ef5bc9-1385-5269-ae8c-64463dca6ccb caption="The article grid viewed through the Winter opening hours changeset. The drawer compares the draft heading with the published one."}
:::

## Confirmation rules

In **Operations**, an operation that reads answers at once. An operation that writes runs a server-side dry run first and shows a review before it runs.

Confirmation rules depend on the environment:

| Environment | Confirmation required |
|---|---|
| Local development or test | Enter or click, except destructive or unknown actions (delete, pull, push, adopt database) require a click |
| Remote development, test, or staging | Click |
| Production or unrecognized environment | Type the environment name, then click |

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

In demo mode, Event handlers is labeled **Handlers**. Viewing jobs, event handlers, and webhooks requires admin sign-in rights; if a list reports missing rights, click **Sign in with admin rights**. That token can manage users, tokens, webhooks, and jobs, and is shared with the local `aronia` CLI. Approving a changeset requires a passkey, so DevTools opens the host's web page for that step; see [CLI](aronia:$cli#aronia-cs-approve-changeset) and [MCP tools](aronia:$mcp-tools#approvals).

Opening a redirect jumps to its target entry. Opening an entry from a changeset displays it in that changeset's context when supported by the host.

DevTools is a pure HTTP client of the Authoring API and never connects directly to a database. Permissions and audit logs behave identically to the CLI, and remote hosts work the same as local ones. Because it reuses the CLI's credential store, signing in once works for both.

## Keyboard shortcuts

On macOS, use `Cmd` instead of `Ctrl` and `Option` instead of `Alt`.

| Shortcut | Where | What it does |
|---|---|---|
| `Ctrl+O` | Anywhere | List the environments configured in the `aronia` CLI |
| `Ctrl+P` | Anywhere | Run any command by name |
| `F1` | Anywhere | List all keyboard shortcuts |
| `Ctrl+F` | Any view except Project | Open **Find an entry** |
| `Ctrl+F` | Project | Search the log |
| `F8` | Project | Jump to the first error in the log |
| `Alt+P` | Anywhere | Open the Project view |
| `Ctrl+Shift+O` | Project | Open a folder containing `aronia.json` |
| `Ctrl+3` | Project | Open the Content actions for the project |
| `Space` | Lists and grids | Open the selected entry or record in the drawer |
| `Alt+Left` | Drawer | Step back in the navigation trail |
| `Ctrl+Shift+P` | Content | Switch between the **Pages** and **Types** tabs |
| `F2` | Grid or drawer | Edit a field, or set one field across selected entries |
| `Enter` | Grid or drawer | Save a short text, number, date, or choice value |
| `Ctrl+S` | Drawer | Save all changes in the entry, including Markdown and JSON |
| `Shift+Enter` | Editor | Insert a newline |
| `Escape` | Editor or **Find an entry** | Close the editor or the finder |
| `Ctrl+E` | Anywhere | List active changesets and switch to one |
| `Ctrl+Shift+E` | Anywhere | Leave the selected changeset's view |
| `Ctrl+A` | Grid | Select all rows |
| `Ctrl+Space` or `Ctrl+click` | Grid | Toggle one row's selection |
| `Alt+0` | Anywhere | Open **Operations** |
| `Ctrl+T` | Operation form | Load a host example |
| `Ctrl+J` | Operation form | View the full JSON payload |
| `Ctrl+Enter` | Operation form | Run the operation or start its dry run |

## Arguments

| Argument | What it does |
|---|---|
| `--demo` | Starts with sample content and environments |
| `--config <folder>` | Stores settings in a custom folder |
| `--dark`, `--light` | Forces the dark or light theme |
| `--size 1440x900` | Sets the window size when used with `--bench` (ignored otherwise) |
| `--cpu`, `--gpu` | On X11, chooses CPU or GPU rendering. By default, CPU is used if the previous window was 1,500,000 pixels or fewer; first launch and larger windows use the GPU |
| `--bench` | Runs a 600-frame scroll benchmark on demo content (implies `--demo`), prints timing results, and exits without reading or writing settings |

## Settings

DevTools stores window size, theme, column layouts, recent queries, recent projects, and trusted project folders in `settings.json` inside an `aronia-devtools` folder in your platform's configuration directory. `--demo` uses `demo.json`, and `--bench` neither reads nor writes settings. If the file is missing or unreadable, DevTools falls back to defaults.

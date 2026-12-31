Editors have the [admin UI](aronia:$admin). Aronia DevTools shows the content, changesets, schema, jobs, event handlers and webhooks of a running Aronia host in one desktop window, and uses the same [Authoring API](aronia:$apis) and permissions as the [CLI](aronia:$cli). It is written in C# with Avalonia and compiles to a native program.

The screenshots use made-up demonstration content and environments, not a real site. [Run Aronia DevTools](aronia:$run-devtools) has the commands and flags.

## Find your way around the window

`Ctrl+O` lists the environments the `aronia` CLI knows. The app uses the CLI's sign-ins and offers to sign in when there is none. The top bar names the open environment and the active changeset, and leads to Content, Changesets, Schema, Jobs, Event handlers, Webhooks, Redirects, Sync, Operations and Project.

The Content place shows a type's entries, up to 20,000, with a type sidebar, a query line and a grid. `F1` lists every shortcut, and `Ctrl+P` runs any command by name. On macOS, `Cmd` takes the place of `Ctrl` and `Option` takes the place of `Alt`.

:::blogImage{picture=96ace2fb-d742-567c-9ae4-e3738d6c7103 caption="The Content place: a type sidebar, a query line and a grid with facet counts, histograms and highlighted matches."}
:::

## Query the content

The first word of the query line is the content type. The rest filters and sorts:

| Term | Entries |
|---|---|
| `harbour` | whose title has the word |
| `field:value` | whose field has the text, or one of several with commas between |
| `place:"Bergen, Norway",Oslo` | the same, where quotes keep a comma or a space in a value |
| `author:<id>` | whose field refers to that entry, at any depth |
| `words>1000`, `updatedAt>=2026-12` | whose number or date is beyond a limit |
| `has:field`, `no:field` | with and without a value |
| `-term` | that the term leaves out |
| `sort:field`, `sort:-field` | all of them, first first or last first |

Tab completes a suggestion, and Up in an unedited line brings back earlier queries. Each column shows its commonest values or a histogram, and a click on one filters by it. Columns can be sorted, resized, fitted, moved and hidden, and are kept for each type.

## Read and edit an entry

`Space` opens the selected entry below the grid or beside it. The drawer shows the entry's fields, its JSON, its references and its history. Following a reference adds a step to the trail, and `Alt+Left` goes back. The **Pages** tab beside **Types**, or `Ctrl+Shift+P`, shows each site's pages as a tree.

Click a field in the drawer, or move to it and press Enter, to edit it. `F2` does the same from the grid for the column you are in. Enter saves a short text, a number, a date or a choice. `Ctrl+S` saves everything you changed in the entry, including Markdown and JSON. `Shift+Enter` breaks the line, and Escape closes the editor and keeps the text, marked **Not saved**.

:::blogImage{picture=d31791e8-3ef4-5b1f-ade9-85d216597215 caption="An entry open in the drawer beside the grid, with its heading being edited. The save button names the changeset, and the status bar counts the unsaved entry."}
:::

Rich text is edited as Markdown. When Markdown cannot express the whole value, the editor uses JSON and says why. References and images are chosen from a list, and a field that cannot be edited says why.

On a development or test host on this machine, nothing is asked. The first save goes into the changeset you used last, or into one called **DevTools edits**, and the top bar names it. Anywhere else, a card asks once which changeset to use. Agreeing takes a click, and on production also the environment's name. Agreeing elsewhere lasts until you choose another changeset, sign in again, or have an hour without a save. Every save goes into that changeset as a draft; nothing goes live until the changeset is published.

When someone else changed the same field, the editor shows their value and yours from when you opened it, and you choose. Changes to other fields do not get in the way. A save has an Undo. Before you leave the changeset, the host or the app, it asks about text that is not saved. Text that is not saved stays in memory while the app is open, never on disk, and the status line counts it.

## Find an entry

`Ctrl+F` opens **Find an entry** in every place except Project, while an environment is open. In the Project place, `Ctrl+F` finds in the log. Type an entry's id, with an optional `:locale` or `@version`, a path such as `/docs/routes` or `docs:/en/routes`, a full URL, or words from its text. The list shows each entry's title, type, locale, status, address or id, and matching text, 20 at a time. The arrow keys move, Enter opens the entry, and Escape closes the search.

:::blogImage{picture=16366a82-2313-535b-b63a-f23919f54bce caption="Find an entry searches by id, path, URL or words, and shows the type, locale, status, address or id and matching text of each result."}
:::

## See content as a changeset has it

`Ctrl+E`, or **No changeset** in the top bar, lists the changesets under way, including those in review, approved or scheduled. After you choose one, the grid, drawer, query and references show content as that changeset has it. The top bar names it with its state. `Ctrl+Shift+E` or the cross beside the name leaves it. The query, selected entry and place in the list stay.

| Mark | The entry |
|---|---|
| `new here`, `changed here` | was made in the changeset, or has a draft there |
| `unpublished here`, `deleted here` | is taken off the site, or deleted, when the changeset is published |
| `here, shared draft` | is in the changeset, and the part shown comes from the shared draft |
| `shared draft` | was never published, and the changeset has no draft of it. The values are those of the shared draft |

When the changeset is published, closed or deleted meanwhile, a message says so and the window shows content without a changeset again. The app reads the state on a refresh and when the window gets the focus. A new window starts without a changeset and suggests the last one and the one `aronia cs use` chose.

:::blogImage{picture=66ef5bc9-1385-5269-ae8c-64463dca6ccb caption="The article grid as the changeset Winter opening hours has it. The drawer compares the draft heading with the published one."}
:::

Select rows with Shift and the arrows, by dragging, or with `Ctrl+A`. `Ctrl+Space` or `Ctrl+click` adds or removes one row. **Set a field**, or `F2`, changes one field in up to 500 entries at once, with a review before anything is written. Markdown, JSON and files cannot be set this way.

## Run an operation

Operations, or `Alt+0`, lists every operation the host has. Type to find one by its name or by what it does. `Ctrl+P` finds them too. An operation that cannot be run from the app is listed with the reason.

The form shows required inputs first. An optional input is a name to press, and stays out of the call until you do. Left out, `null` and an empty text are three different values, and the menu beside an input chooses between them. `Ctrl+T` fills in one of the host's examples, and `Ctrl+J` shows the whole input as JSON.

:::blogImage{picture=306d4147-1f08-56a0-8b06-c92833203a7c caption="The generated form for entries.create. Required inputs come first, and Check sends the call as a dry run."}
:::

`Ctrl+Enter` goes on. An operation that only reads gives its answer at once. Any other is tried by the host without changing anything, and a review shows the environment, where it writes, what would change, and what the host could not try. A review holds for ten minutes. When it runs out, or when the content has changed, click **Check again** for a new dry run and review. Changing the input or the environment ends it.

:::blogImage{picture=7a789689-95a7-5d57-84ba-5951acc03e1e caption="A dry-run review for entries.update on the local development host: the fields before and after, the target, the draft, and the buttons to run it or change the input."}
:::

How you agree depends on the environment:

| Environment | To agree |
|---|---|
| Development or test, on this machine | Enter or a click, except only a click when the operation can delete, pull, push, adopt a database, or has an unknown effect |
| Development, test or staging elsewhere | a click |
| Production, or a kind the app does not know | type the environment's name, then click |

When no answer comes, the call may have been carried out. **Ask again** sends the same call with the same key, so the host does not do it twice. A new review is a new call, and says so. A secret, such as a new token, is shown once, with a button that copies it.

## Production and the other places

A production host has a red frame around its name and the word "production" beside it.

:::blogImage{picture=6b75f7fd-7dff-59b0-9f9c-2df8702d592f caption="A production environment has its name and the word production inside a red frame."}
:::

The top bar leads to the other places, and all work alike. The line over the list finds words in what has been read so far, and **Read more** reads on. `Space` opens a record.

| Place | A record shows |
|---|---|
| Changesets | each field before and after, conflicts and reviews. A published changeset is compared through its entries' versions |
| Schema | a type's fields. **About the list** shows what the next deploy changes, and what would lose data |
| Jobs | the schedule, the latest runs and their errors |
| Event handlers | what the handler waits on, the latest error and its failures |
| Webhooks | the address, the filters and the deliveries |
| Sync | how content moves between this environment and another. **About the list** says whose database it is |

The demo labels the Event handlers place **Handlers**. Jobs, event handlers and webhooks need a sign-in with admin rights. When a listing says they are missing, **Sign in with admin rights** continues in the question. That token can manage users, tokens, webhooks and jobs, and the `aronia` CLI on this machine gets the same rights. Approving a changeset needs a passkey, so the app opens the host's page for it.

A redirect opens the entry it leads to. An entry opened from a changeset is shown as that changeset has it when the host can.

The app is an HTTP client of the Authoring API and never opens a database. Permissions and the audit therefore hold as they do for the CLI, and a remote host works like a local one. It shares the CLI's credentials by copying the CLI's own code for them, so one sign-in serves both.

## Work with the project on this machine

**Project**, or `Alt+P`, works without an environment too. Open a folder that has an `aronia.json` with `Ctrl+Shift+O`, or drop it on the window. Opening it only reads it. **Start** runs the project's own `aronia dev`, and the app asks once for each folder before it runs any of its code.

The log keeps up to 50,000 lines or 8 MB. `Ctrl+F` finds in it, and `F8` goes to the first error. When a build fails, the error stays at the top until the file is fixed and saved. **Check the setup** runs `aronia doctor` and shows what it found, with the commands that fix it to copy.

:::blogImage{picture=3ec1add2-f902-52fe-90f8-1a5d9226fe5d caption="The Project place with the local project running: its host and site addresses, and a log that keeps the latest lines in memory."}
:::

**Content**, or `Ctrl+3`, works with the open environment of the project. It applies the seed or another plan in the project's folder, writes into the seed, or resets the content. Each has a review first. The app offers writing into the seed and resetting the content only for a development or test host on this machine. A reset deletes all content and applies the seed; users, sign-ins and uploaded files stay. It needs admin rights.

Closing the window first waits for a plan, a reset or a seed that is being written, and then stops the project. Closing it again ends the waiting. With an older CLI, a project goes on running if the app crashes, and the page says so.

## Between environments

A push copies published content from one environment to another. Start it in Sync's actions or in the palette, to or from the open environment. The review lists the entries, the ones left out because they were changed where they go, and the files that are sent. It says whether the push publishes at once or waits for approval. Stopping it publishes nothing, and a new push goes on from there. A push is refused when both sides have the same address or database id, or when either side is a restored copy.

:::blogImage{picture=0077109a-bbd0-51c6-a49f-04759829cd6d caption="A push from staging to local, reviewed before it runs: the entries left out, the entries to send, and what the check cannot show."}
:::

When a database was restored from another environment, a line in every place says so. On a non-production host, jobs, webhooks, email, embeddings, pulling and fetching files stay off until the database is adopted. A production host keeps its outbound work on, but pushing is off for any restored database until it is adopted. **Adopt database** in Sync makes it this environment's own, after a review of what is lost. **Fetch files** gets the files that pulled content is missing.

Run **Pull content from another environment** from the command palette (`Ctrl+P`) to copy published content from a source that the open host knows, after a review. It takes several steps and says how far it is.

## What it does not do yet

- Its tests run on Linux, macOS and Windows, but it has been used against a host only on Linux.
- [The downloads](https://github.com/oal/aronia-devtools/releases) are previews, and aren't signed or updated automatically. The app is licensed under MPL-2.0.
- It reads at most 20,000 entries of a type. On a host without `select` on `entries.find`, it reads one entry per request at the host's limit, which Aronia sets to 1,200 requests a minute, so a large type takes minutes. It does not poll; `F5` reads what changed.
- It does not run `codegen` (`dev` runs it), `mcp`, `skill` or `graphql register`. Users, roles, tokens, clients and connections have no places of their own.
- The drawer does not edit rich text and components visually. Use the [admin UI](aronia:$admin) for that.

Presence, field claims, and edit leases keep work apart when more than one person, or a person and an agent, edits an entry. None of them merges concurrent edits inside a single formatted text field: a formatted text field is claimed as one field.

## Presence

The page tree, entry lists, and editor show who currently has an entry open for editing, and any agents that wrote to it in the last minute. Read-only viewers are not shown. Avatars display the editor's name.

- **Agents:** Shown as the user they act for, labeled "through an agent", along with the client name and request. Agent conversations are never exposed. See [Agents](aronia:$agents).
- **Visibility:** Presence in a request or site you cannot access is hidden.
- **Clearing:** A closed tab clears within a minute.

## Live updates

Open admin screens refresh automatically when their data changes, covering entries, entry history, Today, requests and reviews, approvals, and the events list. All tabs in a browser share one live stream.

The live stream sends change notices, never content, and only for what you may see, so normal permissions and visibility rules apply. See [Authoring API](aronia:$authoring-api#presence-and-live-stream) for event types, limits, and error reasons.

When the live stream is unavailable, entry, review, Today, and approval screens poll every 30 seconds, while lists and the event log refresh when the window regains focus. The admin reconnects automatically and resumes from its last event cursor, or reloads everything if too many events were missed.

## Field claims

A field claim is an edit lease on a single top-level field. Because drafts merge at the top-level field level ([drafts and changesets](aronia:$changesets#field-level-patches)), a formatted text field or component list is claimed as one unit. An invariant field shared across languages has one claim across all of them.

- A claim starts on the first keystroke or edit, not when focusing or clicking into a field. Browsing claims nothing.
- It ends when you leave the field and your save completes, or when the form closes. Active claims renew while you edit and expire after 2 minutes.
- Fields claimed by someone else appear read-only with their name and a **Take over** button, while other fields on the entry stay editable.
- When the same picture's alt text is shown in more than one field, its rows share one claim and one lease: **Take over** or **Take back** in one row applies to every row showing that picture. While a field is open over the page, only that surface holds the picture's claim, not the form underneath.
- Taking over waits up to 8 seconds for the other editor's pending changes to save. Their form switches to read-only with a **Take back** button.
- Takeovers never lose unsaved text. The displaced editor can keep typing until leaving the field, after which the form holds the text with a **Copy unsaved changes** button and saves a checkpoint in entry history. Only taking the claim back submits those changes.

Actions that affect the whole part, such as reordering a component list, restoring a version, or discarding a draft, require a whole-part lease. They wait for active field claims in that part to finish unless you take them over, and the admin names who holds them.

## Edit leases

A whole-part lease is a short, renewable lock on an entry part within one layer: the shared draft or a request's drafts. It covers every field of the part at once. API clients, agents, and structural admin actions (reordering components, restoring a version, or discarding a draft) use whole-part leases. A whole-part lease blocks all fields on the entry and cannot be acquired while others hold claims unless you take them over.

- All of a person's browser tabs, sessions, and CLI calls share one lease. An agent acting for that person is a separate holder from the person's open form.
- Whole-part leases are advisory by default: writing under someone else's lease returns a warning naming the holder. With `Aronia:Leases:Blocking` set to `true`, the write is refused instead, including on dry runs.
- Publishing skips lease checks, though the publish dialog still names active editors. Unpublishing, deleting, restoring, moving, checkpoints, schema actions, entries created in the same operation, internal Aronia writes, and environment sync also skip leases.
- See [Authoring API](aronia:$authoring-api#presence-and-live-stream) for `drafts.lease` and `drafts.releaseLease`.

## Settings

`Aronia:Live` configures presence and the live stream. `Aronia:Leases` configures field claims and whole-part leases. See [Configuration](aronia:$configuration#platform-surfaces) for all options and limits.

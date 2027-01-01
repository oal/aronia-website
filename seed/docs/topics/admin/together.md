Presence, field claims, live updates, and edit leases are four separate mechanisms with independent lifetimes. None of them merges concurrent edits inside a single formatted text field; formatted text is claimed exclusively as one field.

## Presence

The page tree, entry lists, and editor show who currently has an entry open for editing, as well as any agents that wrote to it in the last minute. Read-only viewers are not shown. Avatars display the editor's name.

- **Agents:** Shown as the user they act for, labeled "through an agent", along with the client name and request. Agent conversations are never exposed. See [Agents](aronia:$agents).
- **Lifetimes:** Open forms send a heartbeat every 15 seconds and expire 45 seconds after the last report, so a closed tab clears within a minute. An agent write displays presence for 60 seconds, up to the first 50 entries modified by an operation.
- **Visibility:** Presence in a request or site the viewer cannot access is hidden.
- **Storage:** Presence is ephemeral state in its own table and writes no events.

## Live updates

Open admin screens refresh automatically when their data changes, covering entries, entry history, Today, requests and reviews, approvals, and the events list. All tabs in a browser share one live stream.

The live stream delivers change hints, never content. Each hint names the type, entry, language, changed top-level fields, actor, changeset, and timestamp. The admin then fetches updated data through standard operations, so normal permissions and visibility rules apply.

Hints are filtered to what the signed-in actor may see. Entry, changeset, draft, presence, and claim hints require content access; other hints require the `admin` scope and `audit.read`. The host re-checks the actor every 30 seconds and closes the stream with `expired` if the token or permissions lapse. See [Authoring API](aronia:$authoring-api#presence-and-live-stream) for event types, limits, and error reasons.

When the live stream is unavailable, entry, review, Today, and approval screens poll every 30 seconds, while lists and the event log refresh when the window regains focus. The admin reconnects automatically and resumes from its last event cursor, or reloads everything if too many events were missed.

Set `Aronia:Live:Enabled` to `false` to disable presence and the live stream. Field claims remain active.

## Field claims

A field claim is an edit lease on a single top-level field. Because drafts merge at the top-level field level ([drafts and changesets](aronia:$changesets#field-level-patches)), a formatted text field or component list is claimed as one unit. An invariant field shared across languages has one claim across all of them.

- A claim starts on the first keystroke or edit, not when focusing or clicking into a field. Browsing claims nothing.
- It ends when you leave the field and your save completes, or when the form closes. Active claims renew every 30 seconds and expire after 2 minutes (`Aronia:Leases:RenewInterval` and `Aronia:Leases:Lifetime`).
- Fields claimed by someone else appear read-only with their name and a **Take over** button, while other fields on the entry stay editable.
- When the same picture's alt text is shown in more than one field, its rows share one claim and one lease: **Take over** or **Take back** in one row applies to every row showing that picture. While a field is open over the page, only that surface holds the picture's claim, not the form underneath.
- Taking over waits up to 8 seconds for the other editor's pending changes to save. Their form switches to read-only with a **Take back** button.
- Takeovers never lose unsaved text. The displaced editor can keep typing until leaving the field, after which the form holds the text with a **Copy unsaved changes** button and saves a checkpoint in entry history. Only taking the claim back submits those changes.

Actions that affect the whole part, such as reordering a component list, restoring a version, or discarding a draft, require a whole-part lease. They wait for active field claims in that part to finish unless you take them over, and the admin names who holds them.

## Edit leases

An edit lease is a short, renewable lock on an entry part within a single layer (either the shared draft or a request's drafts). It covers either one field (a field claim) or the whole part.

Whole-part leases are used by API clients, agents, and structural admin actions (reordering components, restoring a version, or discarding a draft). A whole-part lease blocks all fields on the entry and cannot be acquired while others hold claims unless you take them over. See [Authoring API](aronia:$authoring-api#presence-and-live-stream) for `drafts.lease` and `drafts.releaseLease`.

- **Lifetime:** A lease stays active until it expires or its layer stops accepting writes (a layer accepts writes when it is the shared draft or an open, in-review, or approved request).
- **Conflicts:** Writing under someone else's lease returns a `leasedBy` warning naming the holder. If `Aronia:Leases:Blocking` is `true`, the write fails with `refused`/`draftLeased` instead, including on dry runs.
- **Holders:** A holder is an actor plus, for agents, its client. All of a person's browser tabs, sessions, and CLI calls share one lease. An agent acting for that person is a separate holder from the person's open form.
- **Checked writes:** Draft saves, discards, forks into a request, plans, and content migrations check leases. Writes to the invariant part check every whole-part lease and claims on changed fields. `entries.replacePart` and component list moves check every claim on the part.
- **Unchecked operations:** Publishing skips lease checks, though the publish dialog still names active editors. Unpublishing, deleting, restoring, moving, checkpoints, schema actions, entries created in the same operation, internal Aronia writes, and environment sync also skip leases.
- **Agents and events:** An agent's lease defaults to the layer its writes target; `drafts.releaseLease` never creates that request. Only takeovers write an event (`draft.leaseTakenOver`); taking, renewing, and releasing leases write none.

## Settings

`Aronia:Live` configures presence and the live stream: `Enabled` (`true`), `StreamsPerToken` (`4`), `Streams` (`200`), `PresenceInterval` (`15s`), `PresenceLifetime` (`45s`), and `AgentPresence` (`60s`).

`Aronia:Leases` configures field claims and whole-part leases: `RenewInterval` (`30s`), `Lifetime` (`2m`), and `Blocking` (`false`). See [Configuration](aronia:$configuration#platform-surfaces) for all options and limits.

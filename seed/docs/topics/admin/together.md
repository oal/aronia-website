Presence, field claims, live updates, and edit leases are separate mechanisms with separate lifetimes. None of them merges two writers inside one formatted text. A formatted text is one field, and a claim on it is exclusive.

## Presence

The page tree, the entry lists, and the editor show who has an entry open in an editing form, and which agents wrote to it in the last minute. People who only read are not shown. The avatars name who is editing.

- An agent is shown as the person it works for, "through an agent", the client's name, and the request. Its conversation is never shown. See [Agents](aronia:$agents).
- A form reports presence every 15 seconds, and presence lapses 45 seconds after the last report, so someone whose browser closed is gone within a minute. An agent's write shows it as present for 60 seconds, for up to the first 50 entries an operation writes.
- Presence in a request or a site the reader cannot see is left out.
- Presence is state that expires, not history. It is stored in its own table and writes no events.

## Live updates

Open screens read again when something they show has changed: an entry and its history, Today, requests and review, approvals, and the events list. A browser shares one live stream across its tabs.

- The live stream sends hints, never content. A hint says what changed: the type, entry, language, changed top-level field names, actor, changeset, and time. The admin reads the new content through the ordinary operations, so permissions and visibility apply as they do to every other read.
- Each hint is filtered to what the person may see. Hints about entries, changesets, drafts, presence, and claims need content access; other hints need the `admin` scope and `audit.read`. The host checks the actor again every 30 seconds and ends the stream with `expired` when the token or permissions stop. [Authoring API](aronia:$authoring-api#presence-and-live-stream) lists the events, limits, and error reasons.
- Without the live stream, screens that poll read again on their own timers, every 30 seconds on the entry, review, Today and approval screens; lists and the event log read when the window regains focus. The admin reconnects on its own and resumes from the last event it saw. If it missed too much, it reads everything again.
- `Aronia:Live:Enabled` turns presence and the live stream off. Field claims stay on.

## Field claims

A field claim is an edit lease on one top-level field. Drafts merge by top-level field ([drafts and changesets](aronia:$changesets#field-level-patches)), so a formatted text and a component list are each claimed as one field. A field that all languages share has one claim across them.

- A claim starts at the first change in the field, not when you click or tab into it. Browsing a page claims nothing.
- It ends when the person leaves the field and what they wrote is saved, or when the form closes. It renews every 30 seconds and lapses after 2 minutes (`Aronia:Leases:RenewInterval` and `Aronia:Leases:Lifetime`).
- A field someone else has claimed is read-only, with their name and **Take over**, while the other fields of the entry stay editable.
- Taking over waits for the other form's last unsaved changes to be written, at most 8 seconds. The other form learns of it and becomes read-only, with **Take back**.
- No unsaved edit is lost to a takeover. The field keeps taking text until the person leaves it, then holds the unsaved changes with **Copy unsaved changes**, and a copy is saved in the entry's history as a checkpoint. Only taking the claim back sends them.

Reordering a component list, restoring a version, or discarding a draft acts on the whole part. It needs a whole-part lease, so it waits for everyone with a claim in the part, unless you take their claims over. The admin says who must finish first.

## Edit leases

An edit lease is a short, renewable hold on an entry's part in one layer: the shared draft, or a request's drafts. It covers one field (a field claim) or the whole part.

- Whole-part leases are for API clients and agents, and for the admin's structural actions: reordering a component list, restoring a version, and discarding a draft. A whole-part lease keeps everyone else out of all the entry's fields. It cannot be taken while others have claims, unless you take them over. See the [Authoring API](aronia:$authoring-api#presence-and-live-stream) for `drafts.lease` and `drafts.releaseLease`.
- A lease is live while it is unexpired and its layer can still be written: the shared draft, or a request that is open, in review, or approved.
- Writing under someone else's lease returns a `leasedBy` warning naming the holder. With `Aronia:Leases:Blocking` set to `true`, the write is refused with `refused`/`draftLeased` instead, dry runs included.
- The holder is the actor and, for an agent, its client. A person's tabs, sessions, and CLI share one lease. An agent acting for the person is a holder of its own, separate from the person's open form.
- Writes that meet leases are draft saves, discards and forks into a request, plans, and content migrations. A write to the invariant part meets every whole-part lease and the claims on its changed fields. `entries.replacePart` and a component list move meet every claim on the part.
- Publishing does not take or check a lease, and the publish dialog still names who is editing. These also do not meet leases: unpublishing, deleting, restoring, moving, checkpoints, schema actions, an entry made in the same operation, Aronia itself, and environment sync.
- An agent's lease defaults to the layer its writes go to. `drafts.releaseLease` never makes that request.
- Only a takeover writes an event (`draft.leaseTakenOver`). Taking, renewing, and releasing a lease otherwise write no events.

## Settings

`Aronia:Live` controls presence and the live stream: `Enabled` (`true`), `StreamsPerToken` (`4`), `Streams` (`200`), `PresenceInterval` (`15s`), `PresenceLifetime` (`45s`), and `AgentPresence` (`60s`). `Aronia:Leases` controls `RenewInterval` (`30s`), `Lifetime` (`2m`), and `Blocking` (`false`) for field claims and whole-part leases. [Configuration](aronia:$configuration#platform-surfaces) lists every option and its limit.

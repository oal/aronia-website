Every write in Aronia lands in a draft before going live. Aronia supports two drafting models: the **shared draft** and **changesets**.

## The shared draft

Routine edits go to the **shared draft**: a single draft per entry part shared across the team and published whenever it is ready. It works just like a traditional CMS and fits quick, everyday updates.

To keep editors from accidentally overwriting each other in the admin UI, opening an entry acquires a renewable **edit lease** that renews every 30 seconds and expires after 2 minutes. Leases are advisory by default: they show a warning and allow one-click takeover. Set `Aronia:Leases:Blocking: true` to make them strictly blocking.

## Changesets

Coordinated work belongs in a **changeset**: a bundle of edits spanning multiple entries that you preview together and publish atomically. Changesets fit product launches, site-wide renames, and translation passes.

```sh
dotnet aronia cs new "Spring launch" --use
dotnet aronia set /features heading="Everything you need"
dotnet aronia cs preview          # generate a link showing the site with this changeset applied
dotnet aronia cs publish          # publish every change in one transaction
```

Every command is listed in the [CLI reference](aronia:$cli). You can also schedule a changeset for a future timestamp (`dotnet aronia cs schedule --at 2027-03-01T09:00:00Z`). Aronia validates it against the projected published state at that time, accounting for any earlier scheduled changesets, so conflicts surface when you schedule rather than when the release goes live.

### Changeset lifecycle

A changeset moves through explicit states:

```mermaid
stateDiagram-v2
    accTitle: The states of a changeset
    accDescr: A changeset is open, in review or approved while it takes edits. From any of these it can be published, scheduled or abandoned. A scheduled changeset is published when due, or fails. Unscheduling it, before or after it fails, lets it take edits again. A failed one can also be abandoned.
    state "Takes edits" as editable {
        [*] --> open
        open --> in_review: request review
        in_review --> approved: approve
        in_review --> open: reject
        approved --> in_review: edit
        approved --> open: reject
    }
    editable --> published: publish
    editable --> abandoned: abandon
    editable --> scheduled: schedule
    scheduled --> published: when due
    scheduled --> failed: can't publish
    scheduled --> editable: unschedule
    failed --> editable: unschedule
    failed --> abandoned: abandon
```

| State | Meaning |
|---|---|
| `open` | Accepting edits, entry additions, and structural changes (moves, unpublishes, deletes). A changeset in review or approved accepts them too. |
| `in_review` | Submitted with `dotnet aronia cs review`. A draft checkpoint is captured for every entry and an approval page link is produced. A reviewer approves it, or rejects it with a comment, which sends it back to `open`. |
| `approved` | Signed off by a reviewer after stepping up (passkey with user verification, or the identity provider's multi-factor sign-in). Any subsequent edit invalidates the approval and drops it back to `in_review` (`changeset.approvalDropped`). It can still be rejected, too. |
| `scheduled` | Queued for automatic atomic publication at `publishAt`. It takes no edits. `dotnet aronia cs unschedule` returns it to `approved` if it still has a valid approval, or to `open` otherwise. |
| `published` | Live. A changeset can be published from `open`, `in_review`, or `approved` (only when approved if [approval is required](#isolated-changesets-for-agents)), or when its scheduled time arrives. |
| `failed` | A scheduled publish could not run. Its drafts are kept: unschedule it to reopen it, then fix and reschedule, or abandon it. |
| `abandoned` | Discarded via `dotnet aronia cs abandon`, from any state except `scheduled` and `published`. Its drafts are thrown away and every entry created in it is removed. Nothing is kept to restore, so abandoning always requires confirmation from both users and scripts (see [Abandoning a changeset](#abandoning-a-changeset)). |

The API also lists a `publishing` state, but no changeset is ever in it: a publish is one transaction, so a changeset goes straight to `published`.

### Abandoning a changeset

Abandoning can't be undone: unlike other writes, it leaves no checkpoint to restore. Both users and agents must confirm it. On a terminal, `dotnet aronia cs abandon` shows what will be removed and prompts for confirmation; elsewhere, run it with `--dry-run`, then again with the `--confirm <token>` it prints. The token is bound to the changeset as it was, so an edit made in between causes the call to fail with `approvalStale`, requiring a new dry run. Over the [Authoring API](aronia:$apis), `changesets.abandon` without a token returns `needs_confirmation`. A scheduled changeset must be unscheduled first. The admin also prompts for confirmation before abandoning a changeset.

### Removing an entry from a changeset

`changesets.removeEntry` (the admin's **Remove** on a changeset's page) takes an entry's drafts and structural changes out of a changeset. An entry created in the changeset exists nowhere else, so removing it removes the entry. That is refused while other drafts in the changeset refer to it (`referenced`), or while pages created in the changeset sit under it (`draftedChildren`, which names those pages): remove them first, or move them under another page. Aronia never removes them along with it. Abandoning the changeset removes everything created in it at once.

## Field-level patches

Drafts are stored as **field-level patches**, meaning publishing applies only the fields you actually modified. If a teammate publishes a change to a different field on the same page in the meantime, both edits merge cleanly. If both edits touch the same field, publishing pauses with a conflict marker so you can keep yours, accept theirs, or write a combined value.

## Isolated changesets for agents

When an [AI agent](aronia:$agents) writes through the CLI or MCP, its changes go into its own isolated changeset by default, never into the shared draft or live content. You can review the diff, browse a [live preview](aronia:$preview), and choose to publish or abandon it.

When publishing requires approval, publishing (or scheduling) a changeset without human approval is refused with `approvalRequired`: request a review with `dotnet aronia cs review` and have a reviewer approve it. A publish without a changeset is refused where approval would be required. By default, approval is required only in `production` and only when an agent client attempts to publish. Configure stricter rules under `Aronia:Approvals`:

| Setting | Effect |
|---|---|
| `AgentChangesets: true` | Require approval for any changeset an agent wrote to, even when a human editor publishes it. |
| `FourEyes: true` | Require a second reviewer. Anyone who wrote to the changeset (directly or through an agent) cannot approve it. |
| `Required: true` | Enforce approval globally. |
| `Sites`, `Types`, `Clients` | Enforce approval for specific sites, content types, or client kinds. |

Reviewers approve changesets on the [admin approval page](aronia:$review-and-publish) after stepping up (passkey with user verification, or the identity provider's multi-factor sign-in) within `Aronia:Approvals:StepUpWindow` (10 minutes by default). Each approval is bound to the exact `contentHash` reviewed, so any subsequent edit invalidates it.

## Version history

Every publish records a new, immutable version of each modified entry part. Run `dotnet aronia history <ref>` to inspect past versions, and `dotnet aronia restore-version` to bring an earlier version back as a draft (whole or per `--field`). Drafts also capture checkpoints as you edit (automatically every 10 minutes via `Aronia:History:AutosaveInterval`, plus on explicit saves, review requests, and discards), protecting work in progress from accidental overwrites.

Use a changeset when edits span multiple entries and need to be previewed together and published atomically. This guide covers creating one, making edits, previewing, publishing or scheduling it, abandoning it, removing an entry from it, and inspecting version history. For why changesets exist and how their states and approvals work, see [Drafts and changesets](aronia:$changesets).

## Prerequisites

You need the Aronia CLI (`dotnet aronia`). Every command is listed in the [CLI reference](aronia:$cli).

## Create a changeset and make edits

1. Create a changeset and switch to it:

   ```sh
   dotnet aronia cs new "Spring launch" --use
   ```

2. Make edits as usual. For example:

   ```sh
   dotnet aronia set /features heading="Everything you need"
   ```

## Preview and publish a changeset

1. Preview the changeset to see the site with it applied:

   ```sh
   dotnet aronia cs preview          # generate a link showing the site with this changeset applied
   ```

2. Check the preview link. It shows the site with this changeset applied.

3. Publish every change in one transaction:

   ```sh
   dotnet aronia cs publish          # publish every change in one transaction
   ```

If publishing requires approval, publishing without human approval is refused with `approvalRequired`. See [Drafts and changesets](aronia:$changesets) for the approval rules.

## Schedule a changeset

Schedule a changeset for a future timestamp:

```sh
dotnet aronia cs schedule --at 2027-03-01T09:00:00Z
```

Aronia validates it against the projected published state at that time, accounting for any earlier scheduled changesets, so conflicts surface when you schedule rather than when the release goes live.

To take a scheduled changeset back, unschedule it:

```sh
dotnet aronia cs unschedule
```

Unscheduling returns the changeset to `approved` if it still has a valid approval, or to `open` otherwise. A scheduled changeset that failed to publish can also be unscheduled, then fixed and rescheduled, or abandoned.

## Abandon a changeset

Abandoning can't be undone: unlike other writes, it leaves no checkpoint to restore. Both users and agents must confirm it. On a terminal, `dotnet aronia cs abandon` shows what will be removed and prompts for confirmation; elsewhere, run it with `--dry-run`, then again with the `--confirm <token>` it prints. The token is bound to the changeset as it was, so an edit made in between causes the call to fail with `approvalStale`, requiring a new dry run. Over the [Authoring API](aronia:$apis), `changesets.abandon` without a token returns `needs_confirmation`. A scheduled changeset must be unscheduled first. The admin also prompts for confirmation before abandoning a changeset.

1. Run `dotnet aronia cs abandon --dry-run` to see what will be removed.
2. Run `dotnet aronia cs abandon --confirm <token>` with the token the dry run printed.

## Remove an entry from a changeset

`changesets.removeEntry` (the admin's **Remove** on a changeset's page) takes an entry's drafts and structural changes out of a changeset. An entry created in the changeset exists nowhere else, so removing it removes the entry. That is refused while other drafts in the changeset refer to it (`referenced`), or while pages created in the changeset sit under it (`draftedChildren`, which names those pages): remove them first, or move them under another page. Aronia never removes them along with it. Abandoning the changeset removes everything created in it at once.

## Inspect version history and restore a version

Run `dotnet aronia history <ref>` to inspect past versions, and `dotnet aronia restore-version` to bring an earlier version back as a draft (whole or per `--field`).

Drafts also capture checkpoints as you edit (automatically every 10 minutes via `Aronia:History:AutosaveInterval`, plus on explicit saves, review requests, and discards), protecting work in progress from accidental overwrites.

## How to check it worked

- After `dotnet aronia cs preview`, the preview link shows the site with the changeset applied.
- After `dotnet aronia cs publish`, the changeset is `published` and its changes are live.
- After `dotnet aronia cs unschedule`, the changeset takes edits again, in `approved` or `open`.
- `dotnet aronia history <ref>` lists the past versions of the entry.

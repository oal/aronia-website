Every write in Aronia lands in a draft before going live. Aronia supports two drafting models: the **shared draft** and **changesets**.

## The shared draft

Routine edits go to the **shared draft**: a single draft per entry part shared across the team and published whenever it is ready. It works just like a traditional CMS and fits quick, everyday updates.

## Changesets

Coordinated work belongs in a **changeset**: a bundle of edits spanning multiple entries that you preview together and publish atomically. Changesets fit product launches, site-wide renames, and translation passes.

```sh
dotnet aronia cs new "Spring launch"
dotnet aronia set /features heading="Everything you need"
dotnet aronia cs preview          # generate a link showing the site with this changeset applied
dotnet aronia cs publish          # publish every change in one transaction
```

Every command is listed in the [CLI reference](aronia:$cli). You can also schedule a changeset for a future timestamp. Aronia validates it against the projected published state at that time, accounting for any earlier scheduled changesets, so conflicts surface when you schedule rather than when the release goes live.

## Field-level patches

Drafts are stored as **field-level patches**, meaning publishing applies only the fields you actually modified. If a teammate publishes a change to a different field on the same page in the meantime, both edits merge cleanly. If both edits touch the same field, publishing pauses with a conflict marker so you can keep yours, accept theirs, or write a combined value.

## Isolated changesets for agents

When an [AI agent](aronia:$agents) writes through the CLI or MCP, its changes go into its own isolated changeset by default, never into the shared draft or live content. You can review the diff, browse a [live preview](aronia:$front-ends), and choose to publish or abandon it.

When publishing requires approval, the changeset enters review. By default, approval is required only in production and only when an agent client attempts to publish. A human editor can still publish an agent's changeset directly unless `Aronia:Approvals:AgentChangesets` is enabled. Reviewers approve changesets on the [admin approval page](aronia:$review-and-publish) using a passkey, and each approval is cryptographically bound to the exact content reviewed: any subsequent edit invalidates it.

## Version history

Every publish records a new, immutable version of each modified entry part. Run `dotnet aronia history <ref>` to inspect past versions, and `dotnet aronia restore-version` to bring an earlier version back as a draft. Drafts also capture checkpoints as you edit, protecting work in progress from accidental overwrites.

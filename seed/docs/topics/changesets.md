Every write in Aronia lands in a draft, and drafts come in two kinds: the shared draft, and changesets.

## The shared draft

Most edits go to the **shared draft**: one draft per entry part, shared by everyone, published when it's ready. That is how every mainstream CMS works, and it's right for everyday fixes.

## Changesets

Planned work goes into a **changeset** instead: a set of changes to many entries, previewed together and published atomically. A launch, a rename across the site, a translation pass.

```sh
dotnet aronia cs new "Spring launch"
dotnet aronia set /features heading="Everything you need"
dotnet aronia cs preview          # a link that shows the site with the changeset applied
dotnet aronia cs publish          # every change goes live in one transaction
```

A changeset can be scheduled to publish at a time. It is validated against the published state it will meet then, including earlier scheduled changesets, so a problem shows up when you schedule it, not when it comes due.

## Field-level patches

Drafts are **field-level patches**, so publishing applies exactly the fields that changed. If someone published a different field of the same page in the meantime, both changes survive. If they changed the same field, publishing stops with a conflict marker for you to resolve: keep yours, take theirs, or write a new value.

## Agents get their own changeset

When a coding agent or an assistant edits through the CLI or MCP, its writes land in a changeset of its own by default, never in the shared draft. You preview what it did and publish it, or throw it away.

Where publishing needs a person's approval, the changeset goes to review. By default that is only in production, and only when an agent client publishes: a person can still publish an agent's changeset without an approval, unless `Aronia:Approvals:AgentChangesets` is set. A person approves it on the approval page with a passkey, and the approval is bound to the changeset's content: any edit afterwards drops it.

## History

Every publish makes a new, immutable version of each part it changed. `aronia history <ref>` lists them, and `aronia restore-version` brings one back as a draft. Drafts also keep checkpoints while you edit, so an hour of work isn't lost to a bad paste.

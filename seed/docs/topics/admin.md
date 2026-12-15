Aronia ships a built-in editorial interface at `/admin` via `Aronia.Admin` (`cms.AddAdmin()`). It is a first-party surface—never a second system with its own rules: every click calls the same [Authoring API](aronia:$apis) operations as the [CLI](aronia:$cli) and [MCP](aronia:$agents), enforcing identical permissions, validation, and approval checks.

## Workspace structure

- **Site switcher and working-in bar:** Switch between served sites and choose whether edits go to the **shared draft** or into an active [changeset](aronia:$changesets).
- **Content and page tree:** Browse, reorder, and nest tree pages (respecting `[ChildTypes<…>]`, `[ParentTypes<…>]`, and `[LeafPage]`), filter collection entries by status, locale, or editor, and inspect where any entry is referenced before unpublishing or deleting it.
- **Entry editor:** Forms are generated from your C# [content model](aronia:$content-model) using `[Display(Name, Description, Group, Order)]`, `[MultiLine]`, `[Format]`, `[ReadOnly]`, and `[Hidden]`. Rich-text fields use a structured TipTap editor supporting inline typed components (`RichText<T>`) and internal links that survive page moves.
- **Side-by-side live preview and click-to-edit:** Open the live site beside the editor to preview the shared draft or any changeset stack. Clicking any text or marked element in the preview jumps straight to its field in the editor (`Aronia-Stega: 1`), and saving reloads the preview automatically via `/preview/stream`.
- **Full-screen preview:** See the site at the size of the window, walk through it with a changeset applied, and correct text on the page. See [The full-screen preview](aronia:$admin-preview).
- **The assistant:** An optional agent in the admin. Editors ask for changes in words, and it makes them in a changeset to review. See [The assistant](aronia:$admin-assistant).

## Collaboration, history, and safety

- **Autosave and checkpoints:** Edits autosave as field-level patches and periodically capture immutable draft checkpoints (every 10 minutes by default, plus on explicit saves, review requests, and discards). Editors can compare versions side by side and restore an earlier version—whole or field by field—into a draft.
- **Edit leases:** While an editor has an entry open, the admin acquires a renewable edit lease (renewed every 30 seconds, expiring after 2 minutes) so teammates see who is editing the same part. Leases are advisory by default (warnings only, with one-click takeover recorded in the event log) and can be made blocking via `Aronia:Leases:Blocking`.
- **Changeset review and passkey approval:** Agents and teammates submit changesets for review, producing a review page with field-level diffs, a live preview link, and review history. Reviewers approve with a passkey step-up right in `/admin`, cryptographically bound to the exact content hash reviewed.

## Media, People, and System

- **Media library:** Upload images, video, audio, and documents, edit localized alt text and captions, set visual **focal points** for responsive crops, and check "where used" references across drafts and live content.
- **People:** Invite teammates (by email or by copying a single-use 24-hour invitation link when SMTP is not configured), assign roles, generate recovery links, disable or remove accounts, and manage personal passkeys.
- **System:** Users with the corresponding permissions (`webhooks.manage`, `jobs.run`, `handlers.manage`) can inspect and manage webhooks (including delivery logs and redelivery), trigger background jobs with validated JSON input, and monitor [event handler](aronia:$event-handlers) cursor lag, parked failures, replays, and skips.

## Languages and accessibility

The admin interface and sign-in/approval pages ship in **English** and **Norwegian Bokmål** (`nb`) and are checked against **WCAG 2.2 AA**. Translate your own content model's `[Display]` labels by adding `Labels.{language}.resx` files to your model project; the source generator validates resource keys at compile time (`ARN0031`/`ARN0032`).

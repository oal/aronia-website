The agent's revision is now staged in its own changeset. You can inspect the diff, preview it on the site, and decide whether to publish or discard it.

## Inspect the diff

List active changesets (anything not published or abandoned). The agent's work appears as an `agent` changeset in state `open`, `in_review`, `approved`, `scheduled`, `publishing`, or `failed`. Then inspect what publishing it would change:

```sh
dotnet aronia cs ls
dotnet aronia cs diff <changeset>
```

`cs diff` prints the first page of entries, each modified field before and after.

:::callout{tone=note title="cs diff shows only the first 50 entries by default"}
By default, `cs diff` prints only the first page, 50 entries. Pass `--all` to `cs diff` to read every page.
:::

Pass `--all` to `cs ls` if you also want to see published and abandoned changesets.

## Preview it on the site

Generate a [preview link](aronia:$preview) to view the front end with the changeset overlaid on top of the shared drafts over published content. Pass `--no-shared` to preview over published content only. Only someone with the link sees those changes. With the default preview URL, the link opens the home page, so navigate to `/hello` from there; if the site has no preview URL, `cs preview` prints only the token:

```sh
dotnet aronia cs preview <changeset>
```

If the agent makes further edits while you have the preview open, the preview refreshes automatically. Razor and Astro pages reload, and TanStack Start re-runs its loaders.

## Publish or discard

A `scheduled` changeset must first be taken off the schedule with `cs unschedule <changeset>` before it can be published or abandoned (see [Schedule a changeset](aronia:$work-a-changeset#schedule-a-changeset)), while `cs diff` and `cs preview` still work on it. Left on the schedule, it publishes when due if it still validates then; otherwise it moves to `failed`. Publish as yourself, not as the agent. If you run the command inside an agent session, prefix it with `ARONIA_AGENT=0`:

```sh
dotnet aronia cs publish <changeset>
```

The first run does not publish immediately. The prompt needs an interactive terminal, a non-agent run, and no `--json`: then it summarizes what will go live and asks you to confirm. Otherwise, such as in a script or an agent session or with `--json`, it stops and prints the exact command to re-run with `--confirm <token>`. Either way, the entire changeset publishes in one atomic transaction, so all changes go live together or none of them do.

To discard the changeset instead:

```sh
dotnet aronia cs abandon <changeset>
```

:::callout{tone=warning title="Abandoning deletes the changeset for good"}
Abandoning permanently deletes the changeset's drafts and every entry created in the changeset, whoever created them. It prompts for confirmation the same way.
:::

## Approvals in production

In production, an agent cannot publish a changeset without human approval. That default rule applies only in production and only when an agent client initiates the publish. Instead of publishing, the agent requests a review, which gives you a link to the approval page:

```sh
dotnet aronia cs review <changeset>
```

You approve the changeset in the admin, which calls it a **request**. You confirm that it's you by [stepping up](aronia:$security#approvals-and-passkey-step-up) with your passkey or your provider's multi-factor sign-in. Open the link that `cs review` prints. You can also open the admin at `/admin`, choose **Today** in the panel, and find the request under **With an editor**. It isn't under **Waiting for you**, because your agent works for you, so the request counts as yours. Here is a review, shown with sample content:

:::adminShot{shot=review pins="diff decision publish"}
1. **What changes:** the same changes as in `cs diff`, as text or on the page.
2. **Your decision:** **Approve…**, or **Send back…** with a comment for more work.
3. **More:** the other steps. Once the request is approved, the main action is **Publish…**, with **Schedule…** beside it. Approving doesn't publish.
:::

Each approval is bound to the exact content you reviewed. Any later edit invalidates the approval and requires a new sign-off.

You can still publish an agent's changeset directly as yourself without an approval, because the default rule checks who publishes, not who wrote the edits. To require approval for every agent-authored changeset regardless of who publishes it, set `Aronia:Approvals:AgentChangesets` to `true` in your host configuration. [Drafts and changesets](aronia:$changesets#isolated-changesets-for-agents) lists the other approval settings.

:::callout{tone=tip title="Where to go next"}
Read [Drafts and changesets](aronia:$changesets) for the full publishing model, and [The content model](aronia:$content-model) to see everything you can express in C#.
:::

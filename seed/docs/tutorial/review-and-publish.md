The agent's revision is now staged in its own changeset. You can inspect the diff, preview it on the site, and decide whether to publish or discard it.

## Inspect the diff

List open changesets (the agent's appears as an open `agent` changeset), then view what publishing it would change:

```sh
dotnet aronia cs ls
dotnet aronia cs diff <changeset>
```

`cs diff` prints every modified field across every affected entry, before and after. Pass `--all` to `cs ls` if you also want to see published and abandoned changesets.

## Preview it on the site

Generate a [preview link](aronia:$preview) to view the front end with the changeset overlaid on top of published content. Only someone with the link sees those changes. The link opens the home page, so navigate to `/hello` from there:

```sh
dotnet aronia cs preview <changeset>
```

If the agent makes further edits while you have the preview open, the page reloads automatically.

## Publish or discard

Publish as yourself rather than as the agent. If you run the command from inside an agent session, prefix it with `ARONIA_AGENT=0`:

```sh
dotnet aronia cs publish <changeset>
```

The first run does not publish immediately. In an interactive terminal, it summarizes what will go live and asks you to confirm. Outside a terminal (such as in a script or an agent session), it stops and prints the exact command to re-run with `--confirm <token>`. Either way, the entire changeset publishes in a single atomic transaction: all of it goes live together, or none of it does.

To discard the changeset instead:

```sh
dotnet aronia cs abandon <changeset>
```

Abandoning removes the changeset's drafts and every entry the agent created in it, and nothing can bring them back, so it asks you to confirm in the same way.

## Approvals in production

In production, an agent cannot publish a changeset without human approval. That default rule applies only in production and only when an agent client initiates the publish. Instead of publishing, the agent requests a review, which gives you a link to the approval page:

```sh
dotnet aronia cs review <changeset>
```

You approve the changeset in the admin UI using your passkey. The page looks like this, here with demonstration content rather than your project's:

:::adminShot{shot=review pins="diff decision publish"}
1. **What publishing it changes:** the same diff as `cs diff`, field by field.
2. **Your decision:** approve, or reject to send the changeset back for more work.
3. **Publish or schedule:** publish the changeset from here, or pick a time for it to go live.
:::

Each approval is bound to the exact content you reviewed: any subsequent edit invalidates the approval and requires a fresh sign-off.

You can still publish an agent's changeset directly as yourself without going through an approval, because the default rule checks who publishes rather than who authored the edits. If you want every agent-authored changeset to require approval regardless of who publishes it, set `Aronia:Approvals:AgentChangesets` to `true` in your host configuration.

:::callout{tone=tip title="Where to go next"}
Read [Drafts and changesets](aronia:$changesets) for the full publishing model, and [The content model](aronia:$content-model) to see everything you can express in C#.
:::

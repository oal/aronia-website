The agent's change is waiting in a changeset. Read it, look at it on the site, and publish it, or throw it away.

## Read the diff

List the changesets under way (the agent's shows as an open `agent` changeset), then show what publishing it would change:

```sh
dotnet aronia cs ls
dotnet aronia cs diff <changeset>
```

`cs diff` shows every changed field of every entry, before and after. `cs ls --all` also lists the published and abandoned changesets.

## See it on the site

A preview link opens the front end with the changeset applied over what is published. Nobody else sees it. The link opens the front page, so go to `/hello` from there.

```sh
dotnet aronia cs preview <changeset>
```

The page reloads while you look if the agent keeps editing.

## Publish it

Publish as yourself, not as the agent. If you run the command from inside an agent session, prefix it with `ARONIA_AGENT=0`:

```sh
dotnet aronia cs publish <changeset>
```

The first run doesn't publish. On a terminal it shows what it would publish and asks you to confirm. Run without a terminal (from a script, or by an agent), it stops instead and prints the same command with `--confirm <token>` to run. Either way, every change in the changeset goes live in one transaction, or none of it does.

To throw the changeset away instead:

```sh
dotnet aronia cs abandon <changeset>
```

## In production: approval

Outside development, an agent's changeset needs a person's approval before it publishes. The agent asks for a review, and you get a link to the approval page:

```sh
dotnet aronia cs review <changeset>
```

You approve on that page in the admin, with your passkey. An approval is bound to exactly what you reviewed: an edit after it drops the approval, and the changeset has to be approved again.

:::callout{tone=tip title="Where to go next"}
[Drafts and changesets](/docs/topics/changesets) explains the model behind this part, and [The content model](/docs/topics/content-model) covers the rest of what you can declare in C#.
:::

This guide shows how to roll out a changed content model: read the schema plan, approve a plan that destroys data, and deploy without stopping the site. It assumes you have changed a [content model](aronia:$content-model) and built the model project, which writes `aronia.schema.json` and `aronia.graphql`. For how plan steps are classified, see [Schema migrations](aronia:$schema-migrations).

You need:

- Access to the database the host uses, and the CLI (`dotnet aronia`).
- The model project built, with `aronia.schema.json` committed.
- For a plan with a destructive step outside development: `dotnet aronia schema approve`, which opens the approval page for a person to approve the plan hash in the browser after stepping up with a passkey.

## Applying plans and rolling deploys

In development, a non-destructive plan applies automatically on startup and hot reload.

:::callout{tone=warning title="A destructive step holds the whole plan in schemaPending"}
A plan with a destructive step is held as a whole, including its non-destructive steps, in `schemaPending` until you run `dotnet aronia schema apply --allow-destructive`.
:::

In staging and production, a non-destructive plan applies automatically on startup under a lock so only one replica applies it. A plan with a destructive step is held until approved:

1. The host starts in `schemaPending` (`GET /api/query/v1/health` reports `schemaPending`). The Query API continues serving the previous applied schema, while authoring writes pause (`503 schemaPending`).
2. Inspect the plan with `dotnet aronia schema plan` to see every step and affected entry count.
3. Approve the plan hash in the browser after stepping up (`dotnet aronia schema approve` opens the approval page).
4. Apply the approved plan: `dotnet aronia schema apply --plan <planHash>`.

In development, apply a destructive plan with:

```sh
dotnet aronia schema apply --allow-destructive
```

A host that starts while another operation holds what its plan needs, such as a long publish on the older host, waits for it. It doesn't give up after `Aronia:Storage:EntriesWait`. A startup probe or a deploy's health timeout still applies, so allow for your longest publish.

Content that an older host saves while the new one is applying its plan counts too: a removal that had nothing to remove can become destructive, and then waits for approval.

To catch a refused plan or a throwing getter before deploying, run `dotnet MySite.Cms.dll schema check` against the database. It evaluates the schema plan and every published entry with `[Computed]` properties without starting the host or writing to the database. See [Check the schema before a deploy](aronia:$check-before-deploy).

### When a plan cannot apply

In any environment, a plan with a step Aronia cannot apply stops the host from starting. Revert the model change or follow expand/contract.

A plan that builds published documents again is refused when a `[Computed]` getter throws for an entry. The refusal covers every type that fails. For each it names the fields and counts the entries, and it lists the first of them. Correct and publish those entries on a host with the model that is applied now, or make the getter handle the value. See [Computed properties](aronia:$field-types#computed-properties).

During **rolling deploys**, running hosts follow compatible changes. If a host's manifest trails an incompatible change in the database, it refuses writes as `schemaAhead` and reports not-ready. A replica whose manifest has diverged refuses to start with a diagnostic naming the conflicting steps.

## Check that it worked

- `dotnet aronia schema status` shows nothing pending.
- `GET /api/query/v1/health` no longer reports `schemaPending`, and authoring writes work again.
- The host started without an unapplicable-step error, and each replica reports ready.

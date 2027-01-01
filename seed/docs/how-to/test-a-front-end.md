`@aronia-cms/testing` runs [Playwright](https://playwright.dev) tests against a running host and front end. Tests run in parallel against one host without seeing each other's drafts, and published content changes only when a test publishes on purpose:

- Global setup applies a seed plan. Its IDs are deterministic, so running it again repairs any drift without changing other entries.
- Each worker gets its own changeset and a preview token for it. The fixture's `context` (not a context made with `browser.newContext()`) carries the token in the `aronia_preview` cookie (the same cookie set by the preview handshake), so the site displays the worker's drafts over published content without exposing other workers' drafts.
- The `cms` fixture writes into the worker's changeset and removes what the test created or changed afterward, unless you pass `keep: true`.
- A worker's published sandbox, under a parent page you choose, is created on first use (on the first `published: true` create or request for the `sandbox` fixture) and deleted when the worker exits.

For .NET integration tests, see [Test your site](aronia:$testing), and for the host's parameters and members, see the [Aronia.Testing reference](aronia:$testing-reference).

```sh
npm install -D @aronia-cms/testing @playwright/test
```

## Define the seed

`definePlan` takes a plan typed against your generated `Schema`, so a misspelled type, field, or key is a type error, and returns the plan with each key's entry ID in `refs`:

```ts
// e2e/seed.ts
import { definePlan, type Plan } from "@aronia-cms/testing";
import type { Schema } from "../src/aronia.gen";

export const seed = definePlan({
  namespace: "6a0f3c2e-8d41-4b7a-9c5e-2f1d0b8a7e64",
  changeset: { title: "Seed the browser tests" },
  publish: true,
  steps: [
    { create: "page", key: "playground", site: "main", locale: "en", parent: { path: "/" }, fields: { slug: "playground", heading: "Playground" } },
    { create: "page", key: "greeting", site: "main", locale: "en", parent: { $key: "playground" }, fields: { slug: "greeting", heading: "Hello" } },
  ],
} as const satisfies Plan<Schema>);
```

`seed.refs.greeting` is the step's explicit `id` when the step names one, and otherwise UUIDv5 of the namespace and the key; `deterministicId(namespace, key)` computes only the latter. Pick your own namespace UUID.

## Wire up the fixtures

```ts
// e2e/global-setup.ts
import { aroniaGlobalSetup } from "@aronia-cms/testing/playwright";
import { seed } from "./seed";

export default aroniaGlobalSetup(seed, { site: "main" });
```

```ts
// e2e/fixtures.ts
import { aroniaTest } from "@aronia-cms/testing/playwright";
import { schema, type Schema } from "../src/aronia.gen";
import { seed } from "./seed";

export const test = aroniaTest<Schema>({
  site: "main",
  schema,
  sandbox: { type: "page", parent: seed.refs.playground, locale: "en", fields: (name) => ({ slug: name, heading: `Sandbox ${name}` }) },
});

export { expect } from "@aronia-cms/testing/playwright";
```

In `playwright.config.ts`, set `globalSetup: "./e2e/global-setup.ts"` and `use.baseURL` to the front end's address. The fixtures need `baseURL` to set the preview cookie.

The fixtures reach the host at `ARONIA_URL` (default `http://localhost:5180`) with the Authoring API token in `ARONIA_TOKEN`, which must be allowed to write, publish, and create preview tokens. Against a local development host, a loopback-only `Aronia:Authoring:DevelopmentToken` (see [Configuration](aronia:$configuration)) works. `baseUrl` and `token` can also be passed as options to `aroniaTest` and `aroniaGlobalSetup`.

## Write tests

```ts
// e2e/site.spec.ts
import { expect, test } from "./fixtures";
import { seed } from "./seed";

test("a draft shows in the worker's preview only", async ({ cms, page, browser }) => {
  await cms.update(seed.refs.greeting, { heading: "Draft heading" }, { locale: "en" });
  await page.goto("/playground/greeting");
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Draft heading");

  // A browser context of your own has no preview cookie: it sees the published page.
  const visitor = await browser.newContext();
  const published = await visitor.newPage();
  await published.goto("/playground/greeting");
  await expect(published.getByRole("heading", { level: 1 })).toHaveText("Hello");
  await visitor.close();
});

test("published state comes from the worker's sandbox", async ({ cms, sandbox, page }) => {
  await cms.create("page", { slug: "live", heading: "Live in the sandbox" }, { published: true });
  await page.goto(`/playground/${sandbox.name}/live`);
  await expect(page.getByRole("heading", { level: 1 })).toHaveText("Live in the sandbox");
});
```

- `cms.create(type, fields, options)` drafts an entry in the worker's changeset, or with `published: true` publishes it in the sandbox (under its root unless `parent` says otherwise). `cms.update(id, fields, options)` changes an entry in the changeset; field names are checked against the schema.
- `cms.query` is a Query API client that reads through the worker's preview token: what the test's browser sees. `cms.authoring` is the Authoring API client, for any other operation.
- `test.use({ aroniaPreview: false })` turns the preview cookie off, so the browser sees published content only.

:::callout{tone=tip title="Filter listings by your own sandbox"}
Sandbox pages are published, so they appear in every worker's listings. A test that counts a listing should filter by its own sandbox (`sandbox.root` or `sandbox.name`) instead of asserting against the whole site.
:::

When a worker ends, its sandbox is deleted, its changeset abandoned, and its preview token revoked. A worker that crashes before then leaves them behind; the next run's global setup abandons other runs' worker changesets older than two hours and deletes the sandboxes they recorded. Pass `leftovers: false` to `aroniaGlobalSetup` to skip that, or `leftovers: { olderThanMs }` to change the age.

The Aronia repository's sample front end has a complete suite on these fixtures, in `samples/web/e2e`.

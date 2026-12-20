Every Aronia package shares one version: the NuGet packages, the `aronia` CLI, and the `@aronia-cms/*` npm packages. Upgrading means moving all of them to the new version together, regenerating what the build and the CLI generate from them, and deploying the CMS host before anything that reads its database.

There is no upgrade command: you change the version numbers yourself, as below.

## 1. Read the release notes

Each release in the [Release notes](aronia:$changelog) has an **Upgrade** section with the steps for that version, and a **Breaking changes** section that says who each change affects and what to do. Aronia is in preview, so a release can break things. When you skip versions, read every release in between, oldest first.

## 2. Back up production

The host migrates the database when it starts on the new version, and there are no down migrations. Take a backup of the database and the blob store first, as in [Back up, restore, and copy production to staging](aronia:$backups). It is also how you roll back (see [If you need to roll back](#if-you-need-to-roll-back)).

## 3. Move every package to the new version

A project made with `dotnet new aronia` names the version in three places. Change all three to the same version.

**The NuGet packages.** In `Directory.Packages.props`, every Aronia package takes its version from one property:

```xml
<AroniaVersion>0.1.0-preview.14</AroniaVersion>
```

**The CLI.** It's a local tool, pinned in `.config/dotnet-tools.json`. Update it there with:

```sh
dotnet tool update --local aronia.cli --version 0.1.0-preview.14
```

**The npm packages**, if you have a JavaScript front end. Install every `@aronia-cms/*` package your `package.json` lists at the same exact version, for example:

```sh
npm install --save-exact @aronia-cms/client@0.1.0-preview.14 @aronia-cms/preview@0.1.0-preview.14 @aronia-cms/react@0.1.0-preview.14 @aronia-cms/richtext@0.1.0-preview.14 @aronia-cms/tanstack-start@0.1.0-preview.14
```

Include `@aronia-cms/testing` and `aronia-cms` (the CLI for JavaScript projects) if you use them. See the [JavaScript packages reference](aronia:$js-client) for the full list.

Then restore:

```sh
dotnet tool restore
dotnet restore
```

The template restores NuGet packages with lockfiles, and in CI (`ContinuousIntegrationBuild=true`) in locked mode, so commit the updated `packages.lock.json` files along with your npm lockfile.

## 4. Build, regenerate, and test

1. **Build.** `dotnet build` also writes the model project's `aronia.schema.json` and `aronia.graphql`. A new version can change them even when your model didn't change; commit them if they do.
2. **Fix what the build reports.** Breaking changes to the C# API, and new analyzer rules, show up here. The release notes' breaking changes say what to change.
3. **Regenerate the front end's types**, if you have a JavaScript front end. `dotnet aronia codegen` rewrites `aronia.gen.ts` (and, if you use GraphQL, the introspection and trusted documents) for the new version. In CI, `dotnet aronia codegen --check` fails when the module is out of date.
4. **Refresh the agent skill**, if you installed one. The skill is written from the host's operation catalog, which can change between versions. Reinstall it the way you installed it: `dotnet aronia skill install` for the project's, or with `--user` for the one in your home folder. An installed copy with local edits is kept unless you pass `--force`.
5. **Run your tests.** `dotnet test` runs against the new packages and a real database: PostgreSQL 18, or SQLite if your tests are [set up for it](aronia:$testing).

Then start the host locally (`dotnet aronia dev`) and run `dotnet aronia doctor`. It checks that the manifest, `aronia.gen.ts`, and the skill are current, and warns when the CLI's and the host's major and minor versions differ, with the fix for each finding.

## 5. Deploy the CMS host first

When the host starts on the new version, it runs the system migrations before it serves anything:

- Migrations are numbered SQL files shipped in `Aronia.Postgres`. The host applies those the database doesn't have yet, each in its own transaction, and records them in `system_migrations`.
- They run under a PostgreSQL advisory lock, so replicas that start at once wait for each other, and only one applies them.
- With [SQLite storage](aronia:$sqlite) they ship in `Aronia.Sqlite`, and the host copies the database file before it applies them.
- They are forward-only: there are no down migrations.
- A migration that builds an index on a large table holds writes to it while it runs, so a large site's first start on the new version can take longer. Check the release's upgrade steps for what its migrations do.

After the migrations, the host applies the schema plan if your model changed, as on any deploy (see [Schema migrations](aronia:$schema-migrations)). The host accepts no requests until this startup work is done, so a load balancer that waits for `/health/ready` keeps traffic on the old version until then.

Deploy in this order:

1. **The host with the CMS** (the `web` and `worker` roles). Wait until `/health/ready` is healthy.
2. **Site-only hosts**, if you run any. A site-only host of a newer version returns `503` until the CMS host has migrated the database, so it must come second (see [Serve the site from site-only hosts](aronia:$site-only-hosts)).
3. **A headless front end.** If it uses GraphQL, run `dotnet aronia graphql register` against the environment before rolling it out, so the host knows its trusted documents. Registering a document again changes nothing.
4. **Purge your CDN** if the release changed how pages render.

Finally, run `dotnet aronia doctor --env production` from your workstation.

## If you need to roll back

Because migrations are forward-only, the backup is the way back: restore the database and blob store you backed up in step 2, then deploy the previous build against them. Content written on the new version since the backup is lost, so decide quickly.

A host refuses to start on a database that a newer version has migrated, and names the migrations it doesn't know. If you know those migrations don't affect what the older version uses (they only add a table, say), set `Aronia:Storage:AllowNewerDatabase` to `true` to start it anyway. Nothing tests older code against newer tables, so remove the setting once the newer version runs again; until then `dotnet aronia doctor` warns. Versions before 0.1.0-preview.9 don't check, and start without warning.

In a rolling deploy, replicas of the older version that are already running keep running until they are replaced. One that restarts in the middle of the deploy is refused.

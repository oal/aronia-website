A schema change or a changed computed getter can stop a host from starting. `dotnet MySite.Cms.dll schema check` runs the site's own build against its database and reports what startup would do, without serving and without writing. Run it before deploying a new build, or before starting a replacement host.

The command belongs to the host program. `AddAronia` reads it from the arguments, so your `Program.cs` needs no extra line. Only the arguments `schema` then `check`, with their options, are taken; a program's own arguments and any other word start the host as before. A published host runs it the same way, including a ReadyToRun build or a native AOT binary:

```sh
dotnet MySite.Cms.dll schema check
dotnet MySite.Cms.dll schema check --json
```

Configuration comes from the host's own sources. Pass settings as `--Section:Key=value` options after the command, or use environment variables or `appsettings.json`. Use the same configuration the deployed host uses, particularly `Aronia:Access` grants: an approval counts only while its approver still has the permission to apply schema plans. Put `--json` last.

## Run it in CI

Run the check against the database the new build will use, after building the host and before replacing the running one. On PostgreSQL the check only reads and takes no lock that a running host waits for, so it can run beside the live host with a database user that has `SELECT` on Aronia's schema and nothing else. If your database user can't read every table Aronia reads, the check reports `checkIncomplete` instead of guessing.

```yaml
- name: Check the schema before deploying
  env:
    ConnectionStrings__aronia: ${{ secrets.DATABASE_URL }}
    Aronia__Environment: production
  run: dotnet MySite.Cms.dll schema check --json
```

The command fails any step with a non-zero exit code. Keep the JSON report as a CI artifact so a failed step shows which plan steps, entries, or computed values need work. On [SQLite](aronia:$sqlite) only one process can hold the database file at a time: stop the old host before checking, or check a copy made with `storage.backup` or `VACUUM INTO`. While another process has the file, the check exits with code 4 and says how to run it on a copy or with the host stopped.

## What it checks

- **The database's system schema.** A missing or empty database passes with a warning, because startup creates it and there is no content to check. An older schema is read as it is and passes with a warning; if the build needs tables or columns it lacks, the check can't finish and exits with code 4, since startup upgrades it first. A schema a newer version upgraded is refused with code 3, as startup would refuse it, unless `Aronia:Storage:AllowNewerDatabase` lets it start. A database that can't be reached exits with code 4. A database stamped by another environment passes with a warning that the host would start in restored mode; the plan is the same.
- **The schema plan and destructive steps.** It runs the same analysis as `schema.plan` and `schema.apply`: every step with its classification and checks, and any step that can't apply is refused with code 3. A plan that computes page addresses again warns that route collisions are found only when it applies. Outside development, destructive steps need a person's approval of the plan's hash, recorded with `schema.approve`; without one the outcome is `needsApproval` with code 6, and the report names the plan hash and approval page. In development destructive steps need no approval and only warn. An older build than the database's applied model passes when the changes since are expand-compatible and is refused otherwise.
- **Every published entry's computed values.** For every entry type with `[Computed]` properties, the check computes the values of every published entry, whether or not a plan step touches that type. This finds a getter whose body changed and now throws, which changes no manifest. For each type and field that threw it lists how many entries failed, the first five ids, and the first exception, cut at 200 characters. A type with 100,000 published entries took about 15 seconds in the test host and stayed around 30 MB of heap above its baseline. It reads ids in pages of 500 and prints progress to stderr every five seconds on a long run.

The check writes nothing: no migration, no environment stamp, no schema plan, no job, no lock a running host waits for, and no temporary table. It works in an ordinary build, a published ReadyToRun build, and a native AOT host.

## Exit codes

The report goes to standard output. Progress, errors, and logs go to standard error. Without `--json` the report is text: the outcome, the applied and code hashes, the plan's steps with their marks (`breaking`, `destructive`, `refused`) and affected entries, computed failures, approval, what wasn't checked, and warnings. With `--json` it is the [CLI output envelope](aronia:$cli) as one line, with `ok`, `data` carrying the outcome and details, and `meta` carrying the environment, version and warnings. When nothing could be checked the envelope has `ok: false` with an error `code` of `unavailable` and a `reason` of `databaseLocked`, `databaseUnreachable`, or `checkIncomplete`.

A passing check prints:

```text
Schema check: the deploy would go through.
Applied model sha256:…, this build's sha256:….
Plan: nothing to apply.
```

Several problems are all printed. The exit code is the most serious one's, from least to most serious: ok, needs approval, couldn't check, getter threw, refused.

| Exit code | Outcome | Meaning and what to do |
|---|---|---|
| 0 | `ok` | The deploy would go through. Warnings may still describe a restored database, an older system schema, an empty database, or a destructive plan in development. |
| 3 | `refused` | A plan step can't apply, the applied model is too far ahead, the system schema is newer, or starting content is invalid. Fix the model or content, or follow expand and contract, then check again. |
| 4 | `unchecked` | The check couldn't finish: `databaseLocked` on SQLite, `databaseUnreachable`, or `checkIncomplete` when the user can't read everything Aronia reads. Fix the lock, connection, or grants and run it again. |
| 5 | `getterThrew` | A computed getter threw for published entries. The report names the type, field, count, first ids, and exception. Correct and publish those entries on a host with the model that is applied now, or make the getter handle the value, then check again. |
| 6 | `needsApproval` | Destructive steps need a person's approval outside development. Review them, have a person approve the plan at the reported approval path on a running host, apply it with `dotnet aronia schema apply --allow-destructive --plan <hash>`, then check again. |
| 1 | usage or internal | Bad arguments or an internal failure. The error is on stderr, or in the error envelope with `--json`. |
| 130 | cancelled | The check was stopped. |

Exit codes 3, 4, 5, and 6 are the CLI's codes: refused, unreachable, conflict or validation, and needs confirmation. A non-zero code means do not deploy this build yet. For the rules behind the schema plan and computed values, see [Schema migrations](aronia:$schema-migrations). For configuration, see [Deploy Aronia to production](aronia:$deploy).

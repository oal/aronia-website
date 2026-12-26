A schema change or a changed computed getter can stop a host from starting. `dotnet MySite.Cms.dll schema check` runs the site's own build against its database and reports what startup would do, without serving and without writing. Run it before deploying a new build, or before starting a replacement host.

The command belongs to the host program. `AddAronia` reads it from the arguments, so your `Program.cs` needs no extra line. Only the arguments `schema` then `check`, with their options, are taken; a program's own arguments and any other word start the host as before. During the check `MapAronia` maps nothing and resolves no endpoint surface, and no other hosted service or worker is resolved or started. Code in your own `Program.cs` before `Run()` still runs, and code after `Run()` does not: skip your own pre-start work when `args is ["schema", "check", ..]`, or move it into a hosted service. If your program registers its own host lifetime after `AddAronia`, `MapAronia` runs the check itself before the host starts. If the program also never calls `MapAronia`, the check process ends with an error instead of serving. A published host runs the check the same way, including a ReadyToRun build or a native AOT binary:

```sh
dotnet MySite.Cms.dll schema check
dotnet MySite.Cms.dll schema check --json
```

Configuration comes from the host's own sources. Pass settings as `--Section:Key=value` options after the command, or use environment variables or `appsettings.json`. Use the same configuration the deployed host uses, particularly `Aronia:Access` grants: an approval counts only while its approver still has the permission to apply schema plans. The check validates the configuration as startup does; a missing or malformed setting exits with code 1, a report with no stack trace, and no password from a connection string. Put `--json` last.

## Run it in CI

Run the check against the database the new build will use, after building the host and before replacing the running one. On PostgreSQL the check only reads and takes no lock that a running host waits for, so it can run beside the live host with a database user that has `SELECT` on Aronia's schema and nothing else. If your database user can't read every table Aronia reads, the check reports `checkIncomplete` instead of guessing.

```yaml
- name: Check the schema before deploying
  env:
    ConnectionStrings__aronia: ${{ secrets.DATABASE_URL }}
    Aronia__Environment: production
  run: dotnet MySite.Cms.dll schema check --json
```

The command fails any step with a non-zero exit code. Keep the JSON report as a CI artifact so a failed step shows which plan steps, entries, computed values, or configuration settings need work. On [SQLite](aronia:$sqlite) only one process can hold the database file at a time: stop the old host before checking, or check a copy made with `storage.backup` or `VACUUM INTO`. While another process has the file, the check exits with code 4 and says how to run it on a copy or with the host stopped. The check follows startup's header rule: a file that isn't a SQLite database is refused, and a copy whose header says rollback journal mode ignores a write-ahead log beside it and warns that startup moves that log aside to `-wal-replaced`. Without such a `-wal` holding changes it opens the file immutable and writes nothing beside it, including on a read-only copy; with a `-wal` from a killed host it reads the log, may write the `-shm` SQLite rebuilds, and leaves the database and `-wal` unchanged. If that needs a writable folder and yours isn't, the check exits with code 4 and says to copy the database file and its `-wal` to a folder that can be written. A nonempty `-journal` beside the database exits with code 4 and says to let SQLite finish or roll back the transaction, or copy the database after that, because an immutable read would see its uncommitted changes. A folder you can't enter exits with code 4 as well. A missing file or folder stays missing.

## What it checks

- **The configuration.** It runs the host's options validators and reads the storage configuration as startup does. A configuration that keeps the host from starting never gets exit code 0; it exits with code 1 and a report, with `invalidConfiguration` in the JSON envelope. Only a database connection string that failed to parse is reported as an invalid connection string; another configuration exception keeps its own message, with passwords redacted.
- **The database's system schema.** A missing or empty database passes with a warning, because startup creates it and there is no content to check. A site-only host (`Aronia:Roles=site`) doesn't make or migrate the database: its warning says the host with the `web,worker` roles does, and that this host waits for it and answers 503 until then. An older schema is read as it is and passes with a warning; if the build needs tables or columns it lacks, the check can't finish and exits with code 4, since startup upgrades it first; a site-only host is told the host with `web,worker` upgrades it first. A schema a newer version upgraded is refused with code 3, as startup would refuse it, unless `Aronia:Storage:AllowNewerDatabase` lets it start, which is a warning in the report. A database that can't be reached, or refuses the sign-in, exits with code 4. A database stamped by another environment passes with a warning that the host would start in restored mode; the plan is the same.
- **The schema plan and destructive steps.** It runs the same analysis as `schema.plan` and `schema.apply`: every step with its classification and checks, so the report's steps, `supported`, `planHash`, and approval path are what the host would give for the same database and build. When a getter throws for a type the plan projects, the report shows the host's refused step; exit code 5 if that is the only reason a step is refused, or 3 when another step or check refuses the plan too. A plan that computes page addresses again warns that route collisions are found only when it applies. Outside development, destructive steps need a person's approval of the plan's hash, recorded with `schema.approve`; without one the outcome is `needsApproval` with code 6, and the report names the plan hash and approval page. In development destructive steps need no approval and only warn. An older build than the database's applied model passes when the changes since are expand-compatible and is refused otherwise.
- **Every published entry's computed values.** For every entry type with `[Computed]` properties, the check computes the values of every published entry, whether or not a plan step touches that type. This finds a getter whose body changed and now throws, which changes no manifest. For each type and field that threw it lists how many entries failed, the first five ids, and the first exception, cut at 200 characters. A type with 100,000 published entries took about 15 seconds in the test host and stayed around 30 MB of heap above its baseline. It reads ids in pages of 500 and prints progress to stderr every five seconds on a long run; the pass over every published entry computes getters outside the read transaction.

The check writes nothing: no migration, no environment stamp, no schema plan, no job, no lock a running host waits for, and no temporary table. It makes no blob folder and leaves a missing folder missing, and warns when the folder is missing and couldn't be made by this user. It works in an ordinary build, a published ReadyToRun build, and a native AOT host. Ctrl+C and SIGTERM stop it promptly with exit code 130.

## Exit codes

The report goes to standard output. Progress, errors, and logs go to standard error. Without `--json` the report is text: the outcome, the applied and code hashes, the plan's steps with their marks (`breaking`, `not expand-compatible`, `destructive`, `refused`) and affected entries, computed failures, approval, what wasn't checked, and warnings. With `--json` it is the [CLI output envelope](aronia:$cli) as one line, with `ok`, `data` carrying the outcome and details, and `meta` carrying the environment, version and warnings. When nothing could be checked the envelope has `ok: false` with an error `code` of `unavailable` and a `reason` of `databaseLocked`, `databaseUnreachable`, or `checkIncomplete`. A configuration error has `code` `usage` and `reason` `invalidConfiguration`.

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
| 4 | `unchecked` | The check couldn't finish: `databaseLocked` on SQLite, `databaseUnreachable` when the database or its sign-in is refused, `checkIncomplete` when the user can't read everything Aronia reads, a rollback journal with content lies beside the database, a folder the check can't enter, or the database changed during an immutable read. Fix the lock, connection, credentials, grants, journal, folder permissions, or copy and run it again. |
| 5 | `getterThrew` | A computed getter threw for published entries and that is the only reason a plan step is refused. The report names the type, field, count, first ids, and exception. Correct and publish those entries on a host with the model that is applied now, or make the getter handle the value, then check again. |
| 6 | `needsApproval` | Destructive steps need a person's approval outside development. Review them, then start a host with this build. It starts with the plan pending: reads work, and writes are refused until the plan is applied. Have a person approve the plan at the reported approval path on that host, and apply it there with `dotnet aronia schema apply --allow-destructive --plan <hash>`. A host with another build has another plan and hash, so it can't approve this one. |
| 1 | usage, configuration, or internal | Bad arguments, a configuration that keeps the host from starting (`invalidConfiguration`), or an internal failure. The error is on stderr, or in the error envelope with `--json`. |
| 130 | cancelled | Ctrl+C or SIGTERM stopped the check. |

Exit codes 3, 4, 5, and 6 are the CLI's codes: refused, unreachable, conflict or validation, and needs confirmation. A non-zero code means do not deploy this build yet, except code 6: that plan is approved and applied on a host with this build, so deploy it when a person is ready to do that. For the rules behind the schema plan and computed values, see [Schema migrations](aronia:$schema-migrations). For configuration, see [Deploy Aronia to production](aronia:$deploy).

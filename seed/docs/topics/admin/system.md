**System** shows how the site reaches other systems and the work it does in the background. It is at the panel's foot for anyone with `webhooks.manage`, `jobs.run`, `handlers.manage`, or `audit.read`. Each permission shows its own tab, and **Sites** shows for all of them.

## Webhooks

:::adminShot{shot=webhooks pins="newWebhook list"}
1. **New webhook…:** a target URL to post events to, and the events it receives.
2. **Webhooks:** each webhook's URL, events, and state, including any that are failing. Open a webhook to edit it, send a test, inspect its deliveries, or redeliver one.
:::

See [Webhooks](aronia:$webhooks) for the payloads and signatures.

## Jobs

:::adminShot{shot=jobs pins="list runNow"}
1. **Jobs:** each background job with its schedule and last run.
2. **Run now:** trigger a job, with validated JSON input if it accepts parameters. A job that deletes for good says so, and may ask you to verify your identity.
:::

## Event handlers

:::adminShot{shot=handlers pins="tabs parked replay"}
1. **Tabs:** the parts of System you have access to.
2. **Parked events:** events that failed processing and were set aside, along with the error.
3. **Replay:** rerun a parked event. (When a handler waits on a failing event, or for another operation, you can skip that event to park it and unblock the handler. The admin says which of the two it is.)
:::

Monitor each [event handler](aronia:$event-handlers)'s events, kinds, cursor lag, parked failures, replays, and skips.

## Events

The **Events** tab, shown to users with `audit.read`, reads the event log, newest first, 20 events at a time with **Show more**. Filters for type, actor, client, entry, request and since time are in the panel, and stay in the address. The type picker offers each event group's prefix and its individual event types. Each row shows the event type and retention, the actor with its client, links to the entry and the request, and the **Payload**.

A site-limited reader sees only events of changesets they can see and of entries in the sites they read; platform events naming neither are shown. For a limited reader, entries they cannot read in a `changeset.published` payload keep only their id and type, and `changeset.failed` drops their places.

## Sites

**Sites** shows how each site is set up on this host: its id, name, locales, origin, aliases, preview address, and whether search engines may index it. It warns about a missing origin or preview address and names the setting to add. The values come from the model and the host's [configuration](aronia:$configuration#sites-aronia-sites-site), so you can't change them here.

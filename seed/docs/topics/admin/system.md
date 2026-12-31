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

The **Events** tab, shown to users with `audit.read`, reads the event log, newest first, 20 events at a time with **Show more**. Each event is a row with what happened, who did it, and when, and links to the entry and the request. Press an event to open it. It then shows the event type's own name, how long it is kept, the exact time, and the payload. Several can be open at once.

The filters are in the panel, and stay in the address:

- **Type:** one event type, or all of a group. The admin names the events of a request in its own words, such as "Request published". The CLI and the API call the same event `changeset.published`.
- **Who:** `me`, or a person's id.
- **Through:** the client it was done through, such as `aronia-assistant`.
- **Entry id** and **Request id**.
- **From:** a date. The log starts when that day begins in your time zone.

A site-limited reader sees only events of requests they can see and of entries in the sites they read; platform events naming neither are shown. For a limited reader, entries they cannot read in a `changeset.published` payload keep only their id and type, and `changeset.failed` drops their places.

## Sites

**Sites** shows how each site is set up on this host: its id, name, locales, origin, aliases, preview address, and whether search engines may index it. It warns about a missing origin or preview address and names the setting to add. The values come from the model and the host's [configuration](aronia:$configuration#sites-aronia-sites-site), so you can't change them here.

**System** shows how the site reaches other systems and the work it does in the background. Users with the corresponding permissions (`webhooks.manage`, `jobs.run`, `handlers.manage`) see its tabs.

## Webhooks

:::adminShot{shot=webhooks pins="newWebhook list"}
1. **New webhook:** an address to post events to, and the events it gets.
2. **Webhooks:** each one's address, events, and state, including one that is failing. Open one for its delivery log and to redeliver.
:::

See [Webhooks](aronia:$webhooks) for the payloads and signatures.

## Jobs

:::adminShot{shot=jobs pins="list runNow"}
1. **Jobs:** each background job with its schedule and last run.
2. **Run now:** trigger a job, with validated JSON input where it takes some.
:::

## Event handlers

:::adminShot{shot=handlers pins="tabs parked replay"}
1. **Tabs:** webhooks, jobs, and event handlers.
2. **Parked events:** events a handler failed on and set aside, with the error.
3. **Replay:** run the handler on a parked event again, or skip it.
:::

Monitor each [event handler](aronia:$event-handlers)'s cursor lag, parked failures, replays, and skips.

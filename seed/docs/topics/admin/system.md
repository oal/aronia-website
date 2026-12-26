**System** shows how the site reaches other systems and the work it does in the background. Users with the corresponding permissions (`webhooks.manage`, `jobs.run`, `handlers.manage`) see its tabs.

## Webhooks

:::adminShot{shot=webhooks pins="newWebhook list"}
1. **New webhook:** a target URL to post events to, and the events it receives.
2. **Webhooks:** each webhook's URL, events, and state, including any that are failing. Open a webhook to inspect its delivery log or redeliver an event.
:::

See [Webhooks](aronia:$webhooks) for the payloads and signatures.

## Jobs

:::adminShot{shot=jobs pins="list runNow"}
1. **Jobs:** each background job with its schedule and last run.
2. **Run now:** trigger a job, with validated JSON input if it accepts parameters.
:::

## Event handlers

:::adminShot{shot=handlers pins="tabs parked replay"}
1. **Tabs:** webhooks, jobs, and event handlers.
2. **Parked events:** events that failed processing and were set aside, along with the error.
3. **Replay:** rerun a parked event. (When a handler waits on a failing event, or for another operation, you can skip that event to park it and unblock the handler. The admin says which of the two it is.)
:::

Monitor each [event handler](aronia:$event-handlers)'s events, kinds, cursor lag, parked failures, replays, and skips.

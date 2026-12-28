This five-part tutorial builds a working site from an empty folder. You will [scaffold a project](aronia:$create-a-project) from the template, [define a content type](aronia:$model-a-content-type) in C#, [render it](aronia:$render-it) in your front end, [have a coding agent draft a revision](aronia:$let-an-agent-draft), and [review and publish](aronia:$review-and-publish) that change yourself.

The tutorial covers all three front ends in the template: TanStack Start (the default), Astro, and Razor (rendered by the host). Where steps differ, use the tabs to pick your front end. Your choice carries across every page.

Each part builds on the previous one, so work through them in order. Plan on about an hour once the template, tools, and packages are cached; a first run downloads, builds, and installs the front end first.

## What you need

:::variant{for=headless}
You need the .NET 10 SDK, Podman or Docker for Postgres, and Node.js with npm for the front end. Once you create the project and start the dev loop with `dotnet aronia dev`, run `dotnet aronia doctor` in a second terminal to verify the setup.
:::

:::variant{for=razor}
You need the .NET 10 SDK and Podman or Docker for Postgres. Razor pages render inside the host, so you don't need Node.js. Once you create the project and start the dev loop with `dotnet aronia dev`, run `dotnet aronia doctor` in a second terminal to verify the setup.
:::

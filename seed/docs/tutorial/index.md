This five-part tutorial builds a working site from an empty folder. You will [scaffold a project](aronia:$create-a-project) from the template, [define a content type](aronia:$model-a-content-type) in C#, [render it](aronia:$render-it) in your front end, [have a coding agent draft a revision](aronia:$let-an-agent-draft), and [review and publish](aronia:$review-and-publish) that change yourself.

The tutorial covers all three front ends the template offers: TanStack Start (the default), Astro, and Razor, which the host renders itself. Where the steps differ, tabs let you pick yours, and your choice carries across every page.

Each part builds on the previous one, so work through them in order. Plan on about an hour from start to finish.

## What you need

:::variant{for=headless}
The .NET 10 SDK, Podman or Docker for Postgres, and Node.js with npm for the front end. Once your project is created, `dotnet aronia doctor` verifies the full setup.
:::

:::variant{for=razor}
The .NET 10 SDK and Podman or Docker for Postgres. Razor pages render inside the host, so you don't need Node.js. Once your project is created, `dotnet aronia doctor` verifies the full setup.
:::

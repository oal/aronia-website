This five-part tutorial builds a working site from an empty folder. You will [scaffold a project](aronia:$create-a-project) from the template, [define a content type](aronia:$model-a-content-type) in C#, [render it](aronia:$render-it) in Astro, [have a coding agent draft a revision](aronia:$let-an-agent-draft), and [review and publish](aronia:$review-and-publish) that change yourself.

Each part builds on the previous one, so work through them in order. Plan on about an hour from start to finish.

:::callout{tone=note title="What you need"}
The .NET 10 SDK, Podman or Docker for Postgres, and Node.js with npm (for the Astro front end used in this tutorial; Razor front ends require only .NET). Once your project is created, `dotnet aronia doctor` verifies the full setup.
:::

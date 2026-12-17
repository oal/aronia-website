This quickstart gets you a finished blog in about a minute: posts with photos, categories, tags, search and a feed, and the admin to edit them in. To learn how a site like it is built, follow [the tutorial](aronia:$tutorial) instead.

:::variant{for=razor}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.9
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend razor
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

You only need the .NET 10 SDK: no Docker, Node.js or database server. When the terminal says `Running`, the blog is at `http://localhost:5180`.
:::

:::variant{for=astro}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.9
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend astro
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

You need the .NET 10 SDK and a current Node.js (22 or later), but no Docker or database server. When the terminal says `Running`, the blog is at `http://localhost:5181`.
:::

:::variant{for=tanstack}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.9
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend tanstack
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

You need the .NET 10 SDK and a current Node.js (22 or later), but no Docker or database server. When the terminal says `Running`, the blog is at `http://localhost:5181`.
:::

The content is in [a SQLite file](aronia:$sqlite). For most production sites, use PostgreSQL: leave out `--storage sqlite`, and have Docker or Podman running.

This quickstart gives you a working blog in about a minute: posts with photos, categories, tags, search, an RSS feed, and the admin UI to edit them. To learn how a site like it is built, follow [the tutorial](aronia:$tutorial) instead.

:::variant{for=razor}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.11
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend razor
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

You only need the .NET 10 SDK, with no Docker, Node.js, or database server required. When the terminal prints `Running`, open the blog at `http://localhost:5180`.
:::

:::variant{for=astro}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.11
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend astro
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

You need the .NET 10 SDK and Node.js 22 or later, with no Docker or database server required. When the terminal prints `Running`, open the blog at `http://localhost:5181`.
:::

:::variant{for=tanstack}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.11
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend tanstack
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

You need the .NET 10 SDK and Node.js 22 or later, with no Docker or database server required. When the terminal prints `Running`, open the blog at `http://localhost:5181`.
:::

Content is stored in [a SQLite file](aronia:$sqlite). For most production sites, use PostgreSQL instead by omitting `--storage sqlite` with Docker or Podman running.

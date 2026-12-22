This quickstart gives you a working blog in about a minute, with posts, photos, categories, tags, search, an RSS feed, and the admin UI to edit them. To build a site from scratch, follow [the tutorial](aronia:$tutorial).

:::variant{for=razor}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.17
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend razor
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

Requires the .NET 10 SDK. You do not need Docker, Node.js, or a database server. When the terminal prints `Running`, open the blog at `http://localhost:5180`.
:::

:::variant{for=astro}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.17
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend astro
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

Requires the .NET 10 SDK and Node.js 22 or later. You do not need Docker or a database server. When the terminal prints `Running`, open the blog at `http://localhost:5181`.
:::

:::variant{for=tanstack}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.17
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend tanstack
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

Requires the .NET 10 SDK and Node.js 22 or later. You do not need Docker or a database server. When the terminal prints `Running`, open the blog at `http://localhost:5181`.
:::

Content is stored in [a SQLite file](aronia:$sqlite). For most production sites, use PostgreSQL instead by omitting `--storage sqlite` with Docker or Podman running.

This quickstart gives you a working blog, with posts, photos, categories, tags, search, an RSS feed, and the admin UI to edit them. A first run downloads, builds, and installs the front end first, so it takes longer until the template, tools, and packages are cached. To build a site from scratch, follow [the tutorial](aronia:$tutorial).

:::variant{for=razor}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.24
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend razor
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

Requires the .NET 10 SDK. You do not need Docker, Node.js, or a database server. When the terminal prints `Running`, open the blog at `http://localhost:5180`, and the admin UI at `http://localhost:5180/admin`.
:::

:::variant{for=astro}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.24
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend astro
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

Requires the .NET 10 SDK and Node.js 22 or later. You do not need Docker or a database server. When the terminal prints `Running`, open the blog at `http://localhost:5181` (if it does not load yet, the front end's dev server is still starting). The admin UI is at `http://localhost:5180/admin`.
:::

:::variant{for=tanstack}
```sh
dotnet new install Aronia.Templates@0.1.0-preview.24
dotnet new aronia -n MyBlog --starter blog --storage sqlite --frontend tanstack
cd MyBlog
dotnet tool restore
dotnet aronia dev
```

Requires the .NET 10 SDK and Node.js 22 or later. You do not need Docker or a database server. When the terminal prints `Running`, open the blog at `http://localhost:5181` (if it does not load yet, the front end's dev server is still starting). The admin UI is at `http://localhost:5180/admin`.
:::

Content is stored in [a SQLite file](aronia:$sqlite). Omitting `--storage sqlite` uses PostgreSQL instead: `aronia dev` runs PostgreSQL 18 in a Podman or Docker container, and a production host sets `ConnectionStrings:aronia` to a PostgreSQL 18 or later server.

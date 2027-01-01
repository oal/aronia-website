This quickstart gives you a working blog, with posts, photos, categories, tags, search, an RSS feed, and the admin UI to edit them. The first run downloads, builds, and installs the front end, so it takes longer than later runs. To build a site from scratch, follow [the tutorial](aronia:$tutorial).

Without the `aronia` command installed, replace `aronia new` with `dnx Aronia.Cli@0.1.0-preview.27 -y -- new` in the commands below.

:::variant{for=razor}
```sh
aronia new MyBlog --starter blog --storage sqlite --frontend razor
```

Requires the .NET 10 SDK. You do not need Docker, Node.js, or a database server. At the last question, accept `Start dotnet aronia dev now?`, or run `cd MyBlog` and `dotnet aronia dev` afterwards. When the terminal prints `Running`, open the blog at `http://localhost:5180`, and the admin UI at `http://localhost:5180/admin`.
:::

:::variant{for=astro}
```sh
aronia new MyBlog --starter blog --storage sqlite --frontend astro
```

Requires the .NET 10 SDK and Node.js 22 or later. You do not need Docker or a database server. At the last question, accept `Start dotnet aronia dev now?`, or run `cd MyBlog` and `dotnet aronia dev` afterwards. When the terminal prints `Running`, open the blog at `http://localhost:5181` (if it does not load yet, the front end's dev server is still starting). The admin UI is at `http://localhost:5180/admin`.
:::

:::variant{for=tanstack}
```sh
aronia new MyBlog --starter blog --storage sqlite --frontend tanstack
```

Requires the .NET 10 SDK and Node.js 22 or later. You do not need Docker or a database server. At the last question, accept `Start dotnet aronia dev now?`, or run `cd MyBlog` and `dotnet aronia dev` afterwards. When the terminal prints `Running`, open the blog at `http://localhost:5181` (if it does not load yet, the front end's dev server is still starting). The admin UI is at `http://localhost:5180/admin`.
:::

Content is stored in [a SQLite file](aronia:$sqlite). Omitting `--storage sqlite` uses PostgreSQL instead: `aronia dev` runs PostgreSQL 18 in a Podman or Docker container, and a production host sets `ConnectionStrings:aronia` to a PostgreSQL 18 or later server.

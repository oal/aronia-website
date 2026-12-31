Aronia DevTools is a desktop app that connects to an Aronia host through the Authoring API. [Aronia DevTools](aronia:$devtools) explains what the app shows and how its places work. This guide covers how to build it, start it, and choose its arguments.

## What you need

- The .NET 10 SDK.
- The repository at [github.com/oal/aronia-devtools](https://github.com/oal/aronia-devtools). There are no packaged downloads yet.

## Run it against your environments

1. Clone the repository and open its folder:

   ```sh
   git clone https://github.com/oal/aronia-devtools.git
   cd aronia-devtools
   ```

2. Start the app:

   ```sh
   dotnet run -c Release --project src/DevTools
   ```

   The app uses the environments the `aronia` CLI knows and the CLI's sign-ins. If there is no sign-in, it offers to sign in. `Ctrl+O` lists the environments.

3. To try it without a host or network, add `--demo`:

   ```sh
   dotnet run -c Release --project src/DevTools -- --demo
   ```

   The demo uses made-up content and environments. Its settings are kept in `demo.json`, separate from `settings.json`.

## Publish a native AOT build

```sh
dotnet publish src/DevTools -c Release -r linux-x64 -p:PublishAot=true -o artifacts/aot
artifacts/aot/aronia-devtools --demo
```

On Linux x64, this writes `artifacts/aot/aronia-devtools`. The published app takes the same app arguments as `dotnet run --project src/DevTools -- <arguments>`.

## Arguments

| Argument | What it does |
|---|---|
| `--demo` | made-up content |
| `--config <folder>` | another folder for the settings |
| `--dark`, `--light` | the theme |
| `--size 1440x900` | the window's size, with `--bench` (ignored otherwise) |
| `--cpu`, `--gpu` | on X11, draw with the processor or the graphics card. Without either, the processor is used when the last window was 1,500,000 pixels or fewer; a first start or a larger window uses the graphics card |
| `--bench` | uses the demo content (no `--demo` needed), scrolls 600 frames, prints the cost and stops. It reads and writes no settings |

## Settings

The app keeps the window's size, theme, columns, recent queries, latest projects and the folders whose code may run in `settings.json`, in the `aronia-devtools` folder under the platform's configuration folder. With `--demo`, the file is `demo.json`. With `--bench`, no settings file is read or written. A missing or broken file gives the usual settings.

## Check that it worked

- With `--demo`, the window opens with made-up content and needs no sign-in.
- Without `--demo`, `Ctrl+O` lists the environments the `aronia` CLI knows.

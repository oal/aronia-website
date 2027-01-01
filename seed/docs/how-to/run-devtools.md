Install and launch Aronia DevTools, a desktop app that connects to an Aronia host through the Authoring API. For a tour of the app's views and shortcuts, see [Aronia DevTools](aronia:$devtools).

## Install it

Download the build for your platform from the [0.1.0-preview.1 release](https://github.com/oal/aronia-devtools/releases/tag/v0.1.0-preview.1), or check [the releases page](https://github.com/oal/aronia-devtools/releases) for newer builds. You do not need .NET installed to run it.

| System | File | How to start it |
|---|---|---|
| Windows (x64) | `aronia-devtools-0.1.0-preview.1-win-x64.zip` | Unpack the archive and run `aronia-devtools.exe` |
| macOS 14 or later (Apple silicon) | `aronia-devtools-0.1.0-preview.1-osx-arm64.zip` | Unpack the archive, move Aronia DevTools to Applications, and open it |
| Linux (x64) | `aronia-devtools-0.1.0-preview.1-linux-x64.tar.gz` | Unpack the archive and run `aronia-devtools` (requires glibc 2.35+, X11 or XWayland, and fontconfig) |

Each release includes a `SHA256SUMS` file with checksums. Because the preview binaries are unsigned, Windows and macOS warn on first launch:

- **Windows:** Click **More info**, then **Run anyway**.
- **macOS:** Open **System Settings > Privacy & Security**, then click **Open Anyway**.

DevTools does not auto-update. Download new versions from the releases page.

## Run it against your environments

Start the app. It reads environments and sign-ins from the `aronia` CLI and prompts you to sign in if needed. Press `Ctrl+O` (`Cmd+O` on macOS) to list environments.

To explore the app offline without a host, launch it with `--demo`:

```sh
./aronia-devtools --demo                          # Linux
.\aronia-devtools.exe --demo                      # Windows
open -a "Aronia DevTools" --args --demo           # macOS
```

Demo mode uses sample content and stores its settings in `demo.json`, separate from `settings.json`.

## Run it from the source

Building from source requires the .NET 10 SDK:

```sh
git clone https://github.com/oal/aronia-devtools.git
cd aronia-devtools
dotnet run -c Release --project src/DevTools -- --demo
```

Omit `-- --demo` to connect to your own environments.

## Arguments

| Argument | What it does |
|---|---|
| `--demo` | Starts with sample content and environments |
| `--config <folder>` | Stores settings in a custom folder |
| `--dark`, `--light` | Forces the dark or light theme |
| `--size 1440x900` | Sets the window size when used with `--bench` (ignored otherwise) |
| `--cpu`, `--gpu` | On X11, chooses CPU or GPU rendering. By default, CPU is used if the previous window was 1,500,000 pixels or fewer; first launch and larger windows use the GPU |
| `--bench` | Runs a 600-frame scroll benchmark on demo content (implies `--demo`), prints timing results, and exits without reading or writing settings |

## Settings

DevTools stores window size, theme, column layouts, recent queries, recent projects, and trusted project folders in `settings.json` inside an `aronia-devtools` folder in your platform's configuration directory. `--demo` uses `demo.json`, and `--bench` neither reads nor writes settings. If the file is missing or unreadable, DevTools falls back to defaults.

## Check that it worked

- With `--demo`, the window opens with sample content and asks for no sign-in.
- Without `--demo`, `Ctrl+O` lists the environments configured in the `aronia` CLI.

Aronia DevTools is a desktop app that connects to an Aronia host through the Authoring API. [Aronia DevTools](aronia:$devtools) explains what the app shows and how its places work. This guide covers how to install it, start it, and choose its arguments.

## Install it

Download the file for your system from the [0.1.0-preview.1 release](https://github.com/oal/aronia-devtools/releases/tag/v0.1.0-preview.1), or from [the releases page](https://github.com/oal/aronia-devtools/releases) for newer builds. You don't need .NET to run it.

| System | File | How to start it |
|---|---|---|
| Windows (x64) | `aronia-devtools-0.1.0-preview.1-win-x64.zip` | Unpack it and start `aronia-devtools.exe` |
| macOS 14 or later (Apple silicon) | `aronia-devtools-0.1.0-preview.1-osx-arm64.zip` | Unpack it, move Aronia DevTools to Applications and open it |
| Linux (x64) | `aronia-devtools-0.1.0-preview.1-linux-x64.tar.gz` | Unpack it and start `aronia-devtools`. It needs glibc 2.35 or later, X11 or XWayland, and fontconfig |

The release also has `SHA256SUMS`, with the checksum of each file. The downloads aren't signed, so Windows and macOS warn you the first time:

- **Windows** says that it protected your PC. Choose **More info**, then **Run anyway**.
- **macOS** doesn't open the app. Go to **System Settings**, **Privacy & Security**, and choose **Open Anyway**.

The app doesn't update itself. To get a newer version, download it from the same page.

## Run it against your environments

Start the app. It uses the environments the `aronia` CLI knows and the CLI's sign-ins. If there is no sign-in, it offers to sign in. `Ctrl+O` lists the environments (`Cmd+O` on macOS).

To try it without a host or network, start it from a terminal with `--demo`:

```sh
./aronia-devtools --demo                          # Linux
.\aronia-devtools.exe --demo                      # Windows
open -a "Aronia DevTools" --args --demo           # macOS
```

The demo uses made-up content and environments. Its settings are kept in `demo.json`, separate from `settings.json`.

## Run it from the source

You need the .NET 10 SDK.

```sh
git clone https://github.com/oal/aronia-devtools.git
cd aronia-devtools
dotnet run -c Release --project src/DevTools -- --demo
```

Leave out `-- --demo` to use your own environments.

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

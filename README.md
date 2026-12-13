# Bunlay

Bunlay is a background Windows application that puts characters on your
desktop. A tray icon controls and customizes everything. The application
includes 2 built-in characters.

## Install

1. Open the [latest release](https://github.com/ConnorSchutze/bunlay/releases/latest).
2. Download `BunlaySetup-x.y.z.exe` and run it.

The installer puts Bunlay in your user profile, so it asks for no
administrator rights. If the .NET Desktop Runtime is absent, the installer
downloads and installs it once; that 1 component shows an administrator
prompt from Microsoft.

## Use

Bunlay runs in the background. Right-click the tray icon to control the
characters, change the settings, or quit.

### Characters

Bunlay loads characters from 2 folders:

1. `%APPDATA%\Bunlay\characters`: your own characters.
2. The `characters` folder next to the installed program: the built-in
   characters.

A character is a folder with a `manifest.json` and its sprite sheets. Put a
character folder under the first path and restart Bunlay to load it.

An update replaces the program folder, so a removed built-in character
returns. An update never touches `%APPDATA%\Bunlay\characters`.

## Updates

A release build asks GitHub for the newest release on start, then once each
24 hours. When a newer version
exists, the tray shows a notification and the menu gets an "Update to x.y.z"
entry. The update downloads, installs silently, and starts the new version.
Bunlay never installs an update without your click.

## Build from source

The build needs the .NET 10 SDK on Windows. The `global.json` file selects
the exact version.

```
dotnet build Bunlay.slnx
dotnet test Bunlay.slnx
dotnet run --project src/Bunlay.App
```

A source build is a dev build: it never checks for updates. Only a build
from a release tag does.

The release pipeline publishes a single-file build with the `win-x64`
profile, compiles the installer with [Inno Setup 6](https://jrsoftware.org/isinfo.php),
and uploads it to a GitHub release:

```
dotnet publish src/Bunlay.App/Bunlay.App.csproj -p:PublishProfile=win-x64
ISCC /DAppVersion=x.y.z installer\bunlay.iss
```

The git tag is the only version source: the build stamps the binaries from
`git describe`, and the Release workflow creates the tag, so no file in the
repository holds a version number.

## Layout

| Path | Content |
|---|---|
| `src/Bunlay.Core/` | The engine: states, behaviors, and the character data model. It contains no Windows code. |
| `src/Bunlay.App/` | The Windows application: the pet window, drawing, the tray icon, settings, and the updater. |
| `tests/Bunlay.Core.Tests/` | Tests for the engine. |
| `assets/characters/` | 1 folder per built-in character, with 1 `manifest.json` and the sprites. |
| `installer/` | The Inno Setup script. |

## License

[MIT](LICENSE)

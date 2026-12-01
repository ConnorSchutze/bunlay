# Bunlay

Bunlay is a desktop pet for Windows. It shows an animated character in a
transparent window above the other windows.

## Requirements

- Windows 10 or later
- .NET SDK 10.0. The `global.json` file selects the exact version.

## Commands

Run each command from the repository root.

| Action | Command |
|---|---|
| Build all projects | `dotnet build` |
| Start the application | `dotnet run --project src/Bunlay.App` |
| Run the tests | `dotnet test` |

## Layout

| Path | Content |
|---|---|
| `src/Bunlay.Core/` | The engine: states, behaviors, and the character data model. It contains no Windows code. |
| `src/Bunlay.App/` | The Windows application: the pet window, drawing, the tray icon, and settings. |
| `tests/Bunlay.Core.Tests/` | Tests for the engine. |
| `assets/characters/` | 1 folder per character, with 1 `manifest.json` and the sprites. |
| `tools/` | Python scripts for asset work. |

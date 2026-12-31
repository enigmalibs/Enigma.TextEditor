# FEATURE-D6A2 — Update the other NuGet packages

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-d6a2-other-packages`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Bring every other package to its latest version.

## Context & constraints

| Package | From | To |
|---|---|---|
| Avalonia, .Desktop, .Themes.Fluent, .Fonts.Inter, .Headless, .Skia | 12.1.4 | 12.2.2 |
| Enigma.Icons.Avalonia | 1.0.0 | 1.1.1 |
| Microsoft.Extensions.Hosting | 10.0.16 | 11.0.1 |

- Already at their latest version: Avalonia.AvaloniaEdit and AvaloniaEdit.TextMate 12.0.0, AvaloniaUI.DiagnosticsSupport 2.2.3, Enigma.Configuration and Enigma.Logging.NLog 1.0.0, xunit.v3 4.0.4, Microsoft.Testing.Extensions.CodeCoverage 18.12.0.
- The Avalonia packages are a coupled set and move together.
- Hosting 11.0.1 ships assets for `net10.0`; the application keeps targeting .NET 10.
- Tried on a copy before planning: the build has no warning and the suite no new failure.

## Steps

1. Bump the pins in `Directory.Packages.props`, and rewrite the comments that name 12.1.4 and the 10.0.x band, there and in the Desktop project file.
2. Check for obsolete members and changed behaviour in what the application uses.
3. `dotnet list package --outdated`, `--vulnerable` and `--deprecated` afterwards.

## Acceptance criteria

- `dotnet list Enigma.TextEditor.slnx package --outdated` lists nothing.
- The application still starts, on this machine, on the .NET 10 runtime.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Moving the application to .NET 11.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Hosting 10.0.16 or 11.0.1 | 11.0.1 | The request asks for the latest version of every package, and it supports .NET 10. FEATURE-614D held it back by the house rule, without such a request | Staying in the .NET 10 band |
| Avalonia 12.1.6 or 12.2.2 | 12.2.2 | The latest version, and Enigma.Avalonia.Desktop 1.4.0 accepts it | The latest patch of 12.1 |

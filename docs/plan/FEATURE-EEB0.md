# FEATURE-EEB0 — Enigma.Avalonia.Desktop 1.4.0

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-eeb0-enigma-avalonia-desktop`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Move `Enigma.Avalonia.Desktop` from 1.3.0 to **1.4.0**, its latest version, and make use of nothing it changed by accident.

## Context & constraints

- 1.4.0 targets `net10.0` only and needs Avalonia 12.1.4 or later and CommunityToolkit.Mvvm 8.4.2 or later: both hold today, so it can move before the Avalonia set.
- It no longer brings Enigma.Core and BouncyCastle; the solution uses neither.
- Its release notes list behaviour that changed: a content dialog opens with its main button focused; dialog buttons, ribbon buttons and settings cards follow their command. No public member was removed or renamed.
- Where that can meet this application: `Views/DialogKeyboard.cs`, which focuses the default button itself by the template's part names; the dialogs built on `IContentDialogService`; `FileExplorerPrompts`, which drives `IsPrimaryButtonEnabled`; the settings cards of `SettingsPageView`.
- Tried on a copy before planning: the build has no warning and the suite no new failure.

## Steps

1. Bump the pin in `Directory.Packages.props`, with the comment that names 1.3.0.
2. Read `DialogKeyboard` against the new focus behaviour; remove what the library now does itself only if every dialog test still passes without it.
3. Check that no transitive dependency of 1.3.0 was relied on.

## Acceptance criteria

- `Enigma.Avalonia.Desktop` is at 1.4.0, and the comments say so.
- In every dialog, the button that `Enter` presses is the one it was.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- The accent palette and the other additions of 1.4.0.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Bump it alone or with the Avalonia set | Alone, in its own item | The request names it first and apart, and its floor is met by 12.1.4 | One item for both |
| Keep `DialogKeyboard` | Decided by the dialog tests in the build | The library may now do the same work | Removing it unseen |

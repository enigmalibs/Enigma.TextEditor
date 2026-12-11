# FEATURE-C6A8-PHASE01 — Copy paths from the explorer

**Item:** FEATURE-C6A8 — Copy paths & tab context menu
**Branch:** `feature/feature-c6a8-phase01-explorer-copy-path`
**Run:** feature/2026-12-11-paths-vim-mouse-colours

## Summary

The explorer's right-click menu now copies paths: **Copy Path** (Shift+Alt+C) puts the full path of the file or folder
on the clipboard, and **Copy Relative Path** (Ctrl+Shift+Alt+C) puts its path from the explorer's folder. Over the
tree's empty part, nothing is selected and Copy Path copies the open folder itself; the relative path is then not
offered. The "Reading…" / "No access" rows offer neither. The status line confirms (`Copied <path>`) or says why
nothing was copied.

- `IClipboardService` / `ClipboardService`: the system clipboard, handed the main window's in `App.RegisterHosts`, as
  the dialog hosts are. It throws before then, and logs and rethrows a clipboard the platform refuses.
- `WorkspaceViewModel.CopyPathAsync(path)`: the one place a path is copied and reported. The tab menu (PHASE02) will
  use it too.
- `FileExplorerViewModel`: `CopyPathCommand`, `CopyRelativePathCommand`, `CopyTarget`, `RelativeCopyTarget`; their
  can-execute follows the selection and the folder.
- `FileExplorerView`: two menu items after Delete, and the two keys in the tree.
- Key bindings help: two rows in the explorer's section.

## Files/modules touched

- Created:
  - `src/Enigma.TextEditor.Desktop/Services/IClipboardService.cs`
  - `src/Enigma.TextEditor.Desktop/Services/ClipboardService.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/FakeClipboardService.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/FileExplorerCopyPathTests.cs`
  - `docs/done/FEATURE-C6A8-PHASE01.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/App.axaml.cs`
  - `src/Enigma.TextEditor.Desktop/Extensions/ServiceCollectionExtensions.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/WorkspaceViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/FileExplorerViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/HelpCatalog.cs`
  - `src/Enigma.TextEditor.Desktop/Views/FileExplorerView.axaml`, `FileExplorerView.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Infrastructure/EditorHarness.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/CompositionRootTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/FileExplorerViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-C6A8.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where a clipboard failure is logged | In `ClipboardService` (warning, then rethrown) | Keeps `WorkspaceViewModel` free of a logger; the workspace turns it into the status line's words |
| Which failures count | `InvalidOperationException` (no clipboard yet) and `ExternalException` (the platform's, e.g. a COM error on Windows) | The two ways a copy fails without being a bug |
| Relative path form | `Path.GetRelativePath(folder, entry)`, the platform's separators | What a terminal or a build file in that folder accepts |
| Icons | Phosphor `Copy` and `CopySimple` | Two copies told apart, both in the set the app already uses |
| The tests' clipboard | `EditorHarness.Clipboard`, a recording fake; one composition-root test goes through the real service to the headless window's clipboard | VM and view tests never touch the developer's clipboard |

## Deviations & follow-ups

- No deviation from the plan.
- Follow-up: README's explorer paragraph lists the right-click menu's create/rename/delete. It is still true but does
  not name the copies yet; the next release's notes and README pass should mention them.

## Documentation sweep

- Edited: the in-app key bindings help (`HelpCatalog`) lists the two new keys.
- Checked, nothing made untrue: `README.md`, `RELEASENOTES.md` (written per release), `docs/RELEASE.md`. There is no
  `CLAUDE.md` or `AGENTS.md`.

## Build/test evidence

- **Run baseline** (run branch `feature/2026-12-11-paths-vim-mouse-colours` @ `d3f0708`, before the first dev branch,
  Debug):
  - `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx`: 3489 tests, 3487 passed, 0 failed, 2 skipped
    (`DocumentFileAtomicWriteTests.ASymbolicLink_StaysALink_AndTheFileItPointsAtIsWritten`,
    `DocumentFileAtomicWriteTests.AFilesPermissions_AreKept`, both environment-bound).
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx`: 3502 tests, 3500 passed, 0 failed, 2 skipped (the baseline's).
- Tests added (13):
  - `FileExplorerCopyPathTests` (9): no folder offers neither; a file's full path and the status line; a folder's
    path; nothing selected copies the folder shown and offers no relative path; a nested file's relative path; a row
    about a folder offers neither; a selection change re-raises can-execute; a refusing clipboard (two kinds) is
    reported on the status line, with no dialog.
  - `FileExplorerViewTests` (2): a folder row's menu has both items with their commands and gestures, and Copy Path
    copies the folder's path; Shift+Alt+C and Ctrl+Shift+Alt+C in the tree copy the selected row's paths.
  - `CompositionRootTests` (2): `IClipboardService` resolves; one instance under both names, throwing before
    `RegisterHosts` and writing to the window's clipboard after.
- Fix cycles used: 0 of 3.

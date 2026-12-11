# FEATURE-C6A8-PHASE02 — Tab context menu

**Item:** FEATURE-C6A8 — Copy paths & tab context menu
**Branch:** `feature/feature-c6a8-phase02-tab-menu`
**Run:** feature/2026-12-11-paths-vim-mouse-colours

## Summary

A right-click on a tab opens a menu about that tab: **Close** (Ctrl+F4, `:q`), **Close Others**, **Close to the
Right**, **Close All**, **Copy Path**, **Split Right** and **Split Down**. The right-click does not show the tab, as in
a browser's strip. Over the strip's empty part or its scrollbar, no menu opens.

- `EditorPaneViewModel`: six commands taking the tab (`CloseOtherTabsCommand`, `CloseTabsToRightCommand`,
  `CloseAllTabsCommand`, `CopyPathCommand`, `SplitTabRightCommand`, `SplitTabDownCommand`) next to the existing
  `CloseTabCommand`, and `RefreshTabCommands()`. Closing several closes tab by tab through `IPaneHost.CloseTabAsync`: each
  unsaved buffer is asked about, and the first cancelled question stops the rest.
- Split Right / Split Down move the tab into a new pane on that side through `SplitWithTab`, which is what dropping it
  on that edge does. They are disabled for a pane's only tab, as the drop is refused.
- `IPaneHost.CopyPathAsync`: the workspace's `CopyPathAsync` from PHASE01, now part of the pane's host.
- `EditorPaneView`: one `ContextMenu` (`TabMenu`) on the tab list. A tunnelling right press is handled, so the list does
  not select the tab. A tunnelling `ContextRequested` makes the tab under the pointer the menu's `DataContext` and
  refreshes the commands' can-execute. After an item runs, the keyboard goes back to the text when the pane still has
  it; a split hands it to the new pane itself.
- The key bindings help has a "Right-click a tab" row.

## Files/modules touched

- Created:
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/TabMenuTests.cs`
  - `docs/done/FEATURE-C6A8-PHASE02.md`
- Modified:
  - `src/Enigma.TextEditor.Desktop/ViewModels/EditorPaneViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/IPaneHost.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/WorkspaceViewModel.cs`
  - `src/Enigma.TextEditor.Desktop/ViewModels/HelpCatalog.cs`
  - `src/Enigma.TextEditor.Desktop/Views/EditorPaneView.axaml`, `EditorPaneView.axaml.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/ViewModels/EditorPaneViewModelTests.cs`
  - `tests/Enigma.TextEditor.Desktop.UnitTests/Views/TabStripViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-C6A8.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the menu knows its tab | The tab becomes the `ContextMenu`'s `DataContext`; items bind the pane's commands (`#Tabs`) with `CommandParameter="{Binding}"` | Commands stay parameterised and testable; a new parameter makes the items re-query can-execute |
| Same tab opened twice, after a Save As | `RefreshTabCommands()` on every request | The parameter does not change then, so nothing else would re-query Copy Path |
| Keeping the right-click from showing the tab | A tunnelling right-button press on the list is marked handled | The list selects on press; the release still raises the context request |
| Icons in the tab menu | None | It sits beside the editor's own menu, which has none |
| Close All on a split's pane | Closes the pane with its last tab | The house rule: closing tabs is how panes go away |

## Deviations & follow-ups

- No deviation from the plan.
- Follow-up (plan *Out of scope*): Reveal the tab's file in the explorer; Copy Relative Path on a tab.
- Follow-up: README's tab paragraph could mention the menu at the next release.

## Documentation sweep

- Edited: the key bindings help (`HelpCatalog`): "Right-click a tab".
- Checked, nothing made untrue: `README.md`, `RELEASENOTES.md` (per release), `docs/RELEASE.md`. There is no `CLAUDE.md`
  or `AGENTS.md`.

## Build/test evidence

- Baseline: the run's, recorded in `docs/done/FEATURE-C6A8-PHASE01.md` (3489 tests, 2 environment skips, 0 warnings).
- **This dev:**
  - `dotnet build Enigma.TextEditor.slnx`: 0 warnings, 0 errors;
  - `dotnet test --solution Enigma.TextEditor.slnx`: 3516 tests, 3514 passed, 0 failed, 2 skipped (the baseline's).
- Tests added (14):
  - `TabMenuTests` (11):
    - Close Others leaves only that tab, showing it;
    - Close to the Right, not offered for the last tab;
    - Close All empties the only pane and closes a split's pane;
    - a cancelled question stops the closing;
    - an unsaved tab is asked about;
    - Copy Path copies the file's path and is not offered for an untitled tab, without showing the tab;
    - Split Right and Split Down move the tab into a new pane with the matching axis (two cases);
    - a pane's only tab cannot be split off;
    - a tab of another pane is offered nothing;
    - `RefreshTabCommands` re-raises can-execute.
  - `TabStripViewTests` (3):
    - right-clicking an inactive tab opens its menu about it without showing it, with the seven items, the command,
      the parameter and the gesture;
    - Close Others from the menu leaves that tab, with the keyboard in its text;
    - right-clicking the strip's empty part opens no menu.
- Fix cycles used: 0 of 3.

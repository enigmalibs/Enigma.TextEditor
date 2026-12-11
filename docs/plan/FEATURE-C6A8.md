# FEATURE-C6A8 — Copy paths & tab context menu

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch (PHASE01):** `feature/feature-c6a8-phase01-explorer-copy-path`
**Branch (PHASE02):** `feature/feature-c6a8-phase02-tab-menu`
**Run:** feature/2026-12-11-paths-vim-mouse-colours

## Objective

A file's or a folder's full path can be put on the clipboard from where the user sees it:

- the explorer — a file, a folder, or the open folder itself (right-click on the tree's empty part);
- a tab — through a new context menu on the tab strip, which also carries the usual tab actions: close, close
  the others, close the ones to the right, close all, and split the tab off to the right or below.

## Context & constraints

- **Explorer.** `FileExplorerView.axaml` already has one `ContextMenu` on the tree (New File…, New Folder…, Rename…,
  Delete), bound to `FileExplorerViewModel` commands. A tunnelling `ContextRequested` handler selects the row under the
  pointer first, or clears the selection over the empty part so that the menu acts on the folder itself.
  `FileTreeNodeViewModel` has `FullPath`, `IsFile`, `IsFolder` and `IsInformational` (the "Reading…" / "No access" rows).
- **Tabs.** `EditorPaneView.axaml` shows the tabs in `ListBox#Tabs`, with no context menu. `EditorPaneViewModel` has
  `CloseTabCommand` (an `AsyncRelayCommand<EditorTabViewModel>`) and reaches the editor area through `IPaneHost`
  (`CloseTabAsync`, `CanSplitWithTab`, `SplitWithTab`, …). `WorkspaceViewModel` is the `IPaneHost`.
- **Splits.** The house rule (`WorkspaceViewModel` remarks, FEATURE-4A9A): a split from the Window menu opens a new
  untitled buffer, so the two halves never start out on one text. Dropping a tab on a pane's edge
  (`SplitWithTab`) *moves* the tab into the new half, and is refused for a pane's only tab.
- **Clipboard.** Nothing in the app has a clipboard service. The hex view and the error dialog reach
  `TopLevel.Clipboard` from their views. A ViewModel cannot, and must stay testable.
- **Status line.** `StatusMessages` (in `WorkspaceViewModel` as `_status`) is the one place short confirmations go.
- **Paths.** `DocumentViewModel.FilePath` (null for an untitled buffer; set for hex tabs too). `FilePaths` (Core) has
  the path comparer.
- Tests: `EditorHarness` (VM wiring over fakes), headless view tests (`HeadlessAvaloniaFixture`, `UiWait`), and the
  clipboard is readable headlessly (`HexCopyMenuTests`).

## Decisions

| Decision | Rationale |
|---|---|
| A new `IClipboardService` (`Services/`), `SetTextAsync(string)`, implemented by `ClipboardService` over the main window's `IClipboard`, handed over in `App.RegisterHosts` like the dialog hosts | VMs stay free of `TopLevel`; tests use a fake |
| `WorkspaceViewModel.CopyPathAsync(string path)` copies and confirms on the status line (`Copied <path>`); the explorer and the tab menu both go through it | One place copies and reports; the explorer already holds the workspace |
| A clipboard failure (no clipboard yet, platform error) is shown on the status line, not as a dialog | Nothing was lost; a dialog would be out of proportion |
| Explorer: **Copy Path** and **Copy Relative Path** (relative to the open folder, `/` or `\` as the platform writes them) | Relative paths are what one pastes into a terminal or a doc from a project folder |
| Explorer: over the empty part, both act on the open folder (Copy Relative Path is then disabled) | Same rule the menu already follows for New File… |
| Informational rows disable both | They are about a folder, not an entry, as Rename/Delete already decide |
| Tab menu: Close · Close Others · Close to the Right · Close All · — · Copy Path · — · Split Right · Split Down | The usual tab actions ("close/split/etc."), no more |
| Right-click on a tab does not activate it; the menu acts on the tab it was opened over | Browser and VS Code convention; activating would swap the editor's text under the user |
| Split Right / Split Down move the tab into a new pane on that side — what dropping it on that edge does (`SplitWithTab`) — and are disabled for a pane's only tab | Keeps the house rule; a menu twin of an existing gesture |
| Close Others / to the Right / All close tab by tab through `CloseTabAsync`, stopping at the first cancelled unsaved-changes question | Same questions as closing each by hand; a cancel means "stop" |
| Copy Path disabled for an untitled tab | Nothing to copy |

## PHASE01 — Copy paths from the explorer

**Status:** DONE

### Steps

1. `Services/IClipboardService.cs` + `ClipboardService.cs`: `SetTextAsync(string text)`; `SetClipboard(IClipboard)`
   once the window exists; throws `InvalidOperationException` before it (as the library's services do). Register as a
   singleton in `AddShell`; hand it the window's clipboard in `App.RegisterHosts`.
2. `WorkspaceViewModel`: inject `IClipboardService`; `public Task<bool> CopyPathAsync(string path)` — copies, shows
   `Copied <path>` (or `Could not copy the path: <reason>`) on the status line. Update the DI root, `EditorHarness`
   (a `FakeClipboardService` recording the texts) and every direct construction.
3. `FileExplorerViewModel`: `CopyPathCommand` and `CopyRelativePathCommand` (`AsyncRelayCommand`), acting on
   `SelectedNode`, else on `FolderPath`; can-execute as decided; notified with the existing selection/folder changes.
   The relative path: `Path.GetRelativePath(FolderPath, node.FullPath)`.
4. `FileExplorerView.axaml`: a separator and the two items (icons `Copy` / `CopySimple` from Phosphor, access keys
   `Copy _Path`, `Copy Re_lative Path`), and keyboard: `Shift+Alt+C` / `Ctrl+Shift+Alt+C` in the tree, shown as the
   items' gestures (VS Code's keys on Windows for the same commands).
5. Tests: VM — file, folder, the open folder (nothing selected), informational row disabled, relative path of a nested
   file, the status line, a failing clipboard; view — the menu has the items, a right-click on a folder row then
   Copy Path puts the folder's path on the (headless) clipboard; DI — the composition root resolves the service.

### Acceptance criteria

- From the explorer's menu, the full path of a file, of a folder and of the open folder lands on the clipboard; the
  relative path of a file or folder too; the status line confirms.
- Informational rows and, for the relative path, the folder itself disable the items.
- Zero warnings, whole suite green.

## PHASE02 — Tab context menu

**Status:** TODO

### Steps

1. `EditorPaneViewModel`: commands taking the tab — `CloseOtherTabsCommand`, `CloseTabsToRightCommand`,
   `CloseAllTabsCommand`, `CopyPathCommand`, `SplitTabRightCommand`, `SplitTabDownCommand` — and
   `RefreshTabCommands()` to re-raise their can-execute. `IPaneHost` gains `CopyPathAsync` (the workspace's).
   Close Others / to the Right / All iterate a snapshot and stop on the first `false` from `CloseTabAsync`.
2. `EditorPaneView`: one `ContextMenu` on the tab list. A tunnelling `ContextRequested` handler finds the tab under the
   pointer (`ListBoxItem.DataContext`), sets it as the menu's `DataContext` (items bind their parameter to it and their
   command to the pane's), refreshes the can-execute, and handles the request (no menu) over the strip's empty part
   or its scrollbar. The menu's items take the keyboard back to the editor once run, as the editor's own menu does.
3. Gestures shown: Close `Ctrl+F4` (the File menu's); the others none.
4. Tests: VM — each command on a 3-tab pane (others/right/all, a cancelled question stops, the last tab of the only
   pane), Copy Path on a saved and an untitled tab, Split Right moves the tab into a new pane on the right and is
   disabled for a single tab; view — right-clicking an inactive tab opens a menu about it and does not activate it;
   Close Others from it leaves only that tab.

### Acceptance criteria

- Right-clicking a tab opens a menu with Close, Close Others, Close to the Right, Close All, Copy Path, Split Right and
  Split Down, acting on that tab; nothing opens over the strip's empty part.
- Closing asks about unsaved changes exactly as closing each tab by hand; a cancel stops.
- Copy Path is disabled for an untitled tab; the splits for a pane's only tab.
- Zero warnings, whole suite green.

## Out of scope

- Reveal the tab's file in the explorer, or in the system's file manager (follow-up).
- Copy Relative Path on a tab (the pane knows no folder to be relative to).
- A context menu on the explorer's header.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How a ViewModel reaches the clipboard | `IClipboardService` handed the window's clipboard at start-up | Testable, no `TopLevel` in VMs, same wiring as the dialog hosts | VMs returning text for the view to copy (two code paths); `Func<TopLevel>` in VMs |
| Who copies and reports | `WorkspaceViewModel.CopyPathAsync`, status-line confirmation | One place; the explorer already depends on the workspace | Each VM with its own clipboard + status dependencies |
| Explorer items | Copy Path + Copy Relative Path | The draft asks for paths of files and folders; the relative one costs one line and is the common need in a project folder | Copy Name; Copy Path only |
| What "Split" on a tab does | Moves the tab into a new pane on that side (= drop on that edge) | Respects the house rule that a split never starts on one shared text; mirrors an existing gesture | Show the buffer in both panes (VS Code); a new untitled pane (the Window menu already does it) |
| Does a right-click activate the tab | No | Browser/VS Code convention; no text swap under the pointer | Activate first, then act on the active tab |
| Tab menu contents | Close, Close Others, Close to the Right, Close All, Copy Path, Split Right, Split Down | The draft's "close/split/etc." without gold-plating | Close Saved, Pin, Reveal in Explorer, Copy Relative Path |
| Explorer keyboard shortcuts | `Shift+Alt+C` / `Ctrl+Shift+Alt+C` in the tree | VS Code's keys on Windows for the same two commands; the tree already takes F2/Delete; Ctrl+Alt is AltGr on the user's keyboards | `Ctrl+Alt+C`; none (menu only) |

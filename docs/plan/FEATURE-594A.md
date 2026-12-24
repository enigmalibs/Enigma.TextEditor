# FEATURE-594A — Follow files changed on disk

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch (PHASE01):** `feature/feature-594a-phase01-file-stamps`
**Branch (PHASE02):** `feature/feature-594a-phase02-buffer-disk-change`
**Branch (PHASE03):** `feature/feature-594a-phase03-view-follow`
**Branch (PHASE04):** `feature/feature-594a-phase04-disk-watcher`
**Branch (PHASE05):** `feature/feature-594a-phase05-save-conflict`
**Run:** feature/2026-12-24-feature-594a

## Objective

A file open in the editor that another program writes is shown as it now is, without being asked, as VS Code does: a
log an application is writing grows in its tab.

- The text is brought up to date **in place**. The caret, a selection and the scroll position stay where they are:
  reading or selecting in the middle of a file that grows is not disturbed.
- The view follows the end of the file **only** when nothing is selected, the caret is on the last line of the file,
  and the end of the text is on screen.
- A buffer with unsaved changes is never touched. Saving it over a file that changed meanwhile asks first.

## Context & constraints

- **Nothing watches files today.** A buffer is read once (`DocumentService.OpenAsync` / `RestoreAsync`) and read again
  only by *Tools → Reopen with Encoding* (`ReopenWithEncodingAsync` → `DocumentViewModel.ApplyReload`).
- **`ApplyReload` cannot be reused as it is.** It assigns `Document.Text`, which drops the caret, the selection and
  the scroll, and raises `Reloading`, on which the view resets Vim to normal mode
  (`EditorPaneView.OnDocumentReloading`).
- **Reading is already shared.** `DocumentFile.ReadAsync` reads a file another program writes (BUG-E344), up to
  `DocumentFile.MaximumBytes` (32 MB), and takes a forced encoding.
- **One buffer, several views.** A `DocumentViewModel` can be shown by several tabs in several panes. Each pane has
  one AvaloniaEdit control showing its active tab's `TextDocument`. A tab that is not showing keeps only a caret
  offset and scroll offsets (`EditorTabViewModel`); a selection does not survive a tab switch.
- **AvaloniaEdit 12.0.0, checked in its assembly:**
  - `TextDocument.Replace` at the end of the text leaves a non-empty selection as it is (its end maps
    `BeforeInsertion`) and leaves a caret that is not at the insertion offset where it is.
  - Setting `TextEditor.CaretOffset` does not scroll. `TextArea.Caret.BringCaretToView()` does.
  - `UndoStack.ClearAll()` throws while an undo group is open, and forgets the group (BUG-375B). Vim's insert
    session holds a group open until `Esc` (`AvaloniaEditVimBuffer.BeginUndoGroup`).
- **Vim.** The engine keeps a visual selection's anchor as an offset. `VimEngine.Reset()` goes to normal mode and
  closes the insert group. `VimEngine.PlaceCaret()` puts a normal-mode caret on a character of its line, does not
  scroll, and does nothing in insert mode. The insert recorder only reads changes while a session is open.
- **The clock pattern exists.** `SessionAutosave` runs on a `TimeProvider` timer, posts its tick to the UI
  `SynchronizationContext` (one pending tick at most) and does its I/O on the thread pool. Tests move a
  `ManualTimeProvider` (`EditorHarness.Clock`) and wait with `UiWait`.
- **Windows, not verifiable on the Linux build machine.** For a file another program holds open and appends to, the
  size read by path (`FileInfo`, `GetFileAttributesEx`) is current, while change notifications and directory listings
  are not updated until the writer closes it. This is why the plan polls by path. PHASE04 lists a manual check.
- **Tests.** Core: real files in `TempDocumentFolder`. Desktop: `EditorHarness` on the headless UI thread
  (`HeadlessAvaloniaFixture`, `[Collection(HeadlessCollection.Name)]`); view tests show `MainWindow` as
  `MainWindowEditorTests.Show` does and read the scroll as `EditorMinimapTests` does (`ExtentHeight`,
  `ViewportHeight`, `VerticalOffset`). The harness leaves Vim on (`AppSettings.VimEnabled` defaults to `true`).
- **Baseline.** On Linux, `HexMouseSelectionTests.APressPastTheLastByteOfAShortRow_SelectsItsLastByte` already fails
  on `main` (checked 2026-12-24). It is not this item's.
- **Commands.** `dotnet build Enigma.TextEditor.slnx` and `dotnet test --solution Enigma.TextEditor.slnx`; one class
  with `--filter-class "*Name"`. Warnings are errors.

## Decisions

- **Detection: polling by path, every 500 ms.** One timer for all open files. Each tick compares a file's size and
  last write time (`FileStamp`) with what the buffer last read or wrote. No `FileSystemWatcher`.
- **What is watched.** Every open text buffer that has a file. Not hex tabs, not untitled buffers.
- **A changed file is read whole**, away from the UI thread, in the buffer's own encoding, and compared with the
  buffer's text. Only the part that differs is replaced (`TextSplice`): an append is an insertion at the end.
- **The undo history goes with a refresh**, as it does with `ApplyReload`. A refresh that changes no text keeps it.
- **Following the end** is decided by each view when the refresh arrives, before the text changes:
  - *keeps to the end*: nothing is selected (and Vim is not in a visual mode) and the caret is on the last line.
    The caret then goes to the end of the new text.
  - *scrolls to the end*: it keeps to the end **and** the bottom of the text was on screen. Scrolling away with the
    wheel pauses the scrolling; scrolling back to the bottom resumes it.
  - Anything else: caret, selection and scroll are left alone.
- **A tab left at the end comes back at the end** when its text grew while another tab was showing.
- **Vim.** An insert session is closed before a refresh (normal mode). A visual selection is kept when the change
  lies after it, and reset to normal mode when the change starts before its end.
- **Unsaved changes win.** A buffer with unsaved changes is not refreshed. The status line says so once. It is
  refreshed by itself once it is clean again (undo back to the saved text, or a save).
- **A deleted file leaves its buffer as it is.** If the file comes back (a rotated log), the buffer follows it.
- **A file that cannot be read again** (locked, grown past 32 MB) leaves the buffer as it is, says so once on the
  status line, and is tried again when the file changes again.
- **Saving over a change asks first** (PHASE05): *Overwrite* or cancel.
- **No setting, no menu item, no new key.** The feature is always on.

## PHASE01 — File stamps and text splices

**Status:** DONE

Core only (`Enigma.TextEditor.Core`, no Avalonia). Nothing calls the new members yet.

### Steps

1. Create `src/Enigma.TextEditor.Core/Documents/FileStamp.cs`:
   ```csharp
   public readonly record struct FileStamp(long Length, DateTime LastWriteTimeUtc);
   ```
   Summary: what a file looked like on the disk when it was last looked at, enough to tell that it was written since.
2. `DocumentFile`: add
   ```csharp
   public static FileStamp? Stamp(string filePath)
   ```
   - `ArgumentException.ThrowIfNullOrWhiteSpace(filePath)`.
   - `FileInfo info = new(FinalTarget(Path.GetFullPath(filePath)));` (the existing private `FinalTarget`, so a
     symbolic link gives its target's stamp).
   - Return `info.Exists ? new FileStamp(info.Length, info.LastWriteTimeUtc) : null`. Catch `IOException` and
     `UnauthorizedAccessException` and return `null`.
   - Remarks: read by path, the file is never opened, so no other program is kept out of it; `null` for a missing
     file, a folder, or a path that cannot be reached.
3. `DocumentContent`: add `public FileStamp? Stamp { get; init; }`. Summary: the file's stamp taken just before it was
   read; `null` for text that was not read from a file.
4. `DocumentFile.ReadAsync`: take `FileStamp? stamp = Stamp(filePath);` **before** `OpenForReading`, and return
   `new DocumentContent(decoded.Text, decoded.Format) { Stamp = stamp }`. `Decode` is unchanged (its `Stamp` is
   `null`). Add to the remarks: the stamp is taken before the read, so a write landing during the read gives an
   older stamp (one more read later) and never a newer one (a change missed).
5. Create `src/Enigma.TextEditor.Core/Documents/TextSplice.cs`:
   ```csharp
   public readonly record struct TextSplice(int Offset, int RemovalLength, string Inserted)
   {
       public bool IsEmpty => (RemovalLength == 0) && string.IsNullOrEmpty(Inserted);

       public static TextSplice Between(string before, string after);
   }
   ```
   `Between` (both arguments non-null, else `ArgumentNullException`):
   - `prefix = before.AsSpan().CommonPrefixLength(after)`;
   - `suffix` = the count of equal characters from both ends, at most `Math.Min(before.Length, after.Length) - prefix`;
   - returns `new(prefix, before.Length - prefix - suffix, after.Substring(prefix, after.Length - prefix - suffix))`.
   The prefix is taken first: `"ab\n"` → `"ab\nab\n"` is an insertion at offset 3, not at 0.
6. Tests, in `tests/Enigma.TextEditor.Core.UnitTests/Documents/`:
   - `FileStampTests.cs` (with `TempDocumentFolder`): a missing file → `null`; a folder → `null`; a file → its
     length in bytes; after bytes are appended → a different stamp; same length and
     `File.SetLastWriteTimeUtc` two seconds later → a different stamp; through a symbolic link → the target's
     length (`Assert.SkipWhen(OperatingSystem.IsWindows(), …)`: creating a link needs a privilege there).
   - `TextSpliceTests.cs`: equal texts → `IsEmpty`; an append → `(before.Length, 0, tail)`; a truncation →
     `(after.Length, removed, "")`; a change in the middle → the smallest run; `"ab\n"` → `"ab\nab\n"` → offset 3;
     empty to text; text to empty; nothing in common. One `[Theory]` over those pairs asserts that
     `before.Remove(Offset, RemovalLength).Insert(Offset, Inserted) == after`.
   - `DocumentFileTests.cs`: `ReadAsync` of an unchanged file returns `Stamp == DocumentFile.Stamp(path)`;
     `DocumentFile.Decode(bytes).Stamp` is `null`.

### Acceptance criteria

- `DocumentFile.Stamp` returns `null` for a missing file and for a folder, and a different value after the file is
  appended to or its write time moves.
- `DocumentFile.ReadAsync(path).Stamp` equals `DocumentFile.Stamp(path)` for a file nobody writes.
- For every pair of the `TextSplice` theory, applying the splice to `before` gives `after`; an append is an
  insertion at `before.Length`.
- `Enigma.TextEditor.Core` still references no Avalonia package.
- Zero warnings; the suite is green against the baseline.

## PHASE02 — Buffers take a disk change in place

**Status:** TODO

`DocumentViewModel` learns its file's stamp and how to take a change without replacing its whole text. Nothing calls
`ApplyDiskChange` in the application yet.

### Steps

1. Create `src/Enigma.TextEditor.Desktop/ViewModels/DiskRefreshEventArgs.cs`:
   ```csharp
   public sealed class DiskRefreshEventArgs(TextSplice change) : EventArgs
   {
       public TextSplice Change { get; } = change;
   }
   ```
2. `DocumentViewModel`: add
   ```csharp
   public event EventHandler<DiskRefreshEventArgs>? Refreshing;
   public event EventHandler<DiskRefreshEventArgs>? Refreshed;
   public FileStamp? DiskStamp { get; private set; }
   public bool IsChangedOnDisk { get; set => SetProperty(ref field, value); }
   public void ApplyDiskChange(DocumentContent content, TextSplice change);
   ```
   - `DiskStamp`: the file as the buffer last read or wrote it; `null` when it never did (untitled, a file that
     does not exist yet, text a session kept). Set from `content.Stamp` in the constructor.
   - `IsChangedOnDisk`: the file changed while the buffer had unsaved changes, so it was not refreshed. Set by what
     watches the file (PHASE04).
   - `Refreshing` remarks: raised before the text changes and the undo history is cleared; a view that holds an
     undo group open on the document (Vim's insert session) closes it here. `Refreshed`: raised after.
3. `ApplyDiskChange`, in this order:
   - `ArgumentNullException` for `content`; `InvalidOperationException` when `IsDirty` (unsaved changes are never
     replaced); `ArgumentOutOfRangeException` when `change.Offset < 0` or
     `change.Offset + change.RemovalLength > Document.TextLength`.
   - `DiskStamp = content.Stamp; IsChangedOnDisk = false;`
   - When `change.IsEmpty`: set `Format` and `FileFormat` to `content.Format`, then return. No event, and the undo
     history is kept.
   - Otherwise: raise `Refreshing`; set `Format` and `FileFormat`; with `_replacing = true` (reset in a `finally`),
     `Document.Replace(change.Offset, change.RemovalLength, change.Inserted)`; then, as `ApplyReload` ends:
     `Document.UndoStack.ClearAll()`, `MarkAsOriginalFile()`, `_formatChanged = false`,
     `_restoredChanges = false`, `IsDirty = false`, `_editedSinceSave = false`; raise `Refreshed`.
4. `ApplyReload`: also `DiskStamp = content.Stamp; IsChangedOnDisk = false;`.
5. `MarkSaved`: new last parameter `FileStamp? diskStamp = null`. Right after `FileFormat` is set, and before the
   early return for a text that moved on: `DiskStamp = diskStamp; IsChangedOnDisk = false;`.
6. `DocumentService.WriteAsync`: take the stamp in the same background work, after the write, and hand it over:
   ```csharp
   FileStamp? stamp = await Task.Run(async () =>
   {
       await DocumentFile.WriteAsync(fullPath, text, format);

       return DocumentFile.Stamp(fullPath);
   });

   document.MarkSaved(fullPath, written, format, stamp);
   ```
7. Tests in `DocumentViewModelTests.cs` (plain tests, as the existing ones; build contents with
   `new DocumentContent(text, TextFileFormat.Default) { Stamp = … }`):
   - an append: the text is the new one, `IsDirty` is `false`, `DiskStamp` is the content's, `Refreshing` then
     `Refreshed` are raised once each with the change;
   - after an edit and `MarkSaved` (history, clean): `ApplyDiskChange` leaves `UndoStack.CanUndo` `false`;
   - an empty splice with the same format: no event, `DiskStamp` updated, `CanUndo` still `true`;
   - an empty splice with other line endings: `Format.LineEndings` and `FileFormat.LineEndings` updated, no event,
     not dirty;
   - a dirty buffer: `InvalidOperationException`, text unchanged;
   - a `TextAnchor` made with `Document.CreateAnchor(offset)` in the middle keeps its offset after an append, and
     moves by the inserted length after an insertion before it (proof that the text is not replaced whole);
   - `IsChangedOnDisk = true`, then `ApplyDiskChange`, `ApplyReload` or `MarkSaved` → `false`.
8. Tests in `DocumentServiceTests.cs`: after `OpenAsync`, `DiskStamp == DocumentFile.Stamp(path)`; after an edit and
   `SaveAsync`, `DiskStamp == DocumentFile.Stamp(path)` and differs from the one before; after
   `ReopenWithEncodingAsync`, `DiskStamp == DocumentFile.Stamp(path)`.

### Acceptance criteria

- `ApplyDiskChange` with an append adds the text, leaves the buffer clean with an empty undo history, and keeps an
  anchor in the middle at its offset.
- `ApplyDiskChange` with an empty splice raises no event and keeps the undo history.
- `ApplyDiskChange` on a buffer with unsaved changes throws and changes nothing.
- A buffer opened, saved or reopened has `DiskStamp` equal to `DocumentFile.Stamp` of its file.
- Every existing `DocumentViewModel` and `DocumentService` test still passes.
- Zero warnings; the suite is green against the baseline.

## PHASE03 — Views keep their place or follow

**Status:** TODO

The pane view reacts to `Refreshing` / `Refreshed`. Tests drive it by calling `ApplyDiskChange` on the shown buffer.

### Steps

1. `VimEditorBehavior`: add three public methods.
   - `PlaceCaret()`: `if (_attached) { _engine.PlaceCaret(); }`.
   - `BeforeDiskRefresh()`: when `_attached` and `_engine.Mode == VimMode.Insert`: `_engine.Reset(); ApplyMode();`.
     Remarks: the undo history is about to be cleared, which the stack refuses inside the insert session's group.
   - `AfterDiskRefresh(bool selectionTouched)`: when `_attached`: in `Visual` or `VisualLine`, reset
     (`_engine.Reset(); ApplyMode();`) only if `selectionTouched`, else do nothing; in any other mode,
     `_engine.PlaceCaret()`.
2. `EditorTabViewModel`: add `public bool KeepsToEnd { get; set; }`. Summary: whether the caret was on the last line
   when last recorded. Not kept in the session.
3. `EditorPaneView.FollowIndentation`: subscribe and unsubscribe `Refreshing` and `Refreshed` beside `Reloading`.
   Add the fields `private bool _keepsToEnd;`, `private bool _scrollsToEnd;`, `private int _refreshReach;`.
4. `OnDocumentRefreshing(object? sender, DiskRefreshEventArgs e)`:
   - set `_keepsToEnd = false; _scrollsToEnd = false;`
   - return unless `sender` is a `DocumentViewModel` whose `Document` is `Editor.Document` (`ReferenceEquals`);
   - `_vim?.BeforeDiskRefresh();`
   - `selecting` = `!Editor.TextArea.Selection.IsEmpty`, or `_vim?.Mode` is `Visual` or `VisualLine`;
   - `_refreshReach` = `Editor.CaretOffset`, or with a selection the larger of it and
     `Selection.SurroundingSegment.EndOffset`;
   - `_keepsToEnd = !selecting && (Editor.TextArea.Caret.Line >= Editor.Document.LineCount);`
   - `_scrollsToEnd = _keepsToEnd && EndIsInView();`
5. `EndIsInView()`: `true` when `_scroll` is `null`, else
   `(_scroll.Offset.Y + _scroll.Viewport.Height) >= (_scroll.Extent.Height - 1)`.
6. `OnDocumentRefreshed(object? sender, DiskRefreshEventArgs e)`, same guard, then in this order:
   - `if (_keepsToEnd) { Editor.CaretOffset = Editor.Document.TextLength; }`
   - `_vim?.AfterDiskRefresh(selectionTouched: e.Change.Offset < _refreshReach);`
   - `if (_scrollsToEnd) { Editor.TextArea.Caret.BringCaretToView(); }` If the headless test shows the view short
     of the end, post that one call at `DispatcherPriority.Background`, as `RestoreViewState` posts its scroll.
   - `RecordKeepsToEnd();`
7. `RecordKeepsToEnd()`: when `ShowsCurrentTab`, `_current.KeepsToEnd = Caret.Line >= Document.LineCount`. Also
   called at the end of `OnCaretPositionChanged`.
8. `RestoreViewState`: a tab left at the end of a text that grew comes back at its end.
   - `caret = Math.Min(tab.CaretOffset, length)`;
   - `toEnd` = `tab.KeepsToEnd`, not hex, and `Document.GetLineByOffset(caret).LineNumber < Document.LineCount`;
   - `Editor.CaretOffset = toEnd ? length : caret;` and, when `toEnd`, `_vim?.PlaceCaret();`
   - in the posted part: when `toEnd`, `Editor.TextArea.Caret.BringCaretToView()` instead of the two
     `ScrollTo…Offset` calls. The hex row and `FocusEditor()` are unchanged.
9. Tests: create `tests/Enigma.TextEditor.Desktop.UnitTests/Views/DiskRefreshViewTests.cs`. A file of 500 short
   lines ending with a line break, opened in the workspace, window shown. A private helper appends text:
   `document.ApplyDiskChange(new DocumentContent(after, document.Format), TextSplice.Between(before, after))`, then
   `Dispatcher.UIThread.RunJobs()`. With `new EditorHarness(settings => settings.VimEnabled = false)`:
   - a selection in the middle (`EditorControl.Select`), view scrolled to the middle → after an append,
     `SelectionStart`, `SelectionLength`, `CaretOffset` and `VerticalOffset` are unchanged;
   - caret at `TextLength`, `Caret.BringCaretToView()`, nothing selected → after an append of 50 lines,
     `CaretOffset == TextLength` and `VerticalOffset` is `ExtentHeight - ViewportHeight` (tolerance 3);
   - caret at `TextLength`, then the scroll viewer's offset put back to the top → after an append,
     `VerticalOffset` is still 0 and `CaretOffset == TextLength`;
   - caret in the middle, nothing selected → `CaretOffset` and `VerticalOffset` unchanged;
   - two tabs: the first left with its caret at the end, the second shown, the first's buffer appended to, the
     first shown again → its caret is at `TextLength` and the view at the end;
   - two panes showing the same buffer (`Workspace.Split`, then `OpenAsync` of the same path): the one at the end
     follows, the one in the middle keeps its caret and offset.
   With Vim on (keys sent as `VimEditingTests` sends them):
   - `v` and two motions in the middle → after an append, the mode is `Visual` and the selection is unchanged;
   - the same, then a splice inserting a line at offset 0 → the mode is `Normal`;
   - `i` with nothing typed → after an append, no exception and the mode is `Normal`; then `i`, a character, `Esc`,
     `u` leaves the text as the append made it;
   - a file without a final line break, `G` → after an append, the caret is on the last character of the text.

### Acceptance criteria

- With a selection, or with the caret away from the last line, an append moves neither the caret, the selection
  nor the scroll.
- With nothing selected, the caret on the last line and the end on screen, an append leaves the caret at the end of
  the text and the view at its bottom.
- With the caret on the last line and the view scrolled away, an append does not scroll.
- With Vim on: a visual selection before an append stays; an open insert session ends without an exception.
- Every existing view test still passes (`MainWindowEditorTests`, `VimEditingTests`, `EditorMinimapTests`).
- Zero warnings; the suite is green against the baseline.

## PHASE04 — Watch the open files

**Status:** TODO

The service that makes it happen. After this phase the feature is on.

### Steps

1. Create `src/Enigma.TextEditor.Desktop/Services/DiskChangeWatcher.cs`, a `public sealed class … : IDisposable`,
   built like `SessionAutosave`:
   ```csharp
   public DiskChangeWatcher(DocumentRegistry registry, StatusMessages status, TimeProvider time,
       ILogger<DiskChangeWatcher> logger);
   public static TimeSpan Interval { get; } = TimeSpan.FromMilliseconds(500);
   public bool IsRunning { get; }
   public void Start();
   public Task CheckNowAsync();
   public void Stop();
   public void Dispose();   // Stop()
   ```
   - `Start()` (UI thread): nothing when running or stopped; captures `SynchronizationContext.Current` (throws
     `InvalidOperationException` without one, as the autosave does), creates the timer on `time` with `Interval`
     for both due time and period, logs once at `Information`.
   - The timer callback posts one tick to the UI thread (`Interlocked` flag, as `SessionAutosave.OnTimer`); the
     tick runs `CheckNowAsync().Forget()`.
   - `Stop()`: disposes the timer, cancels a `CancellationTokenSource` handed to every read, and sets a flag after
     which no result is applied.
2. `CheckNowAsync()` (UI thread): for each buffer of `registry.Documents` (a copy of the list) that is not hex, has
   a `FilePath` and has no check in flight (`HashSet<DocumentViewModel>`), start `CheckAsync`; return
   `Task.WhenAll` of them. A completed task when stopped. Entries for buffers no longer in the registry are dropped
   from the watcher's own collections first.
3. `CheckAsync(document)` captures on the UI thread: `path`, `known = document.DiskStamp`,
   `dirty = document.IsDirty`, `snapshot = document.Document.CreateSnapshot()` (only when not dirty),
   `encoding = known is null ? null : TextEncodings.For(document.FileFormat)`, and the stamp at which the last read
   of this buffer failed, if any. It then awaits `Task.Run` of the reading below, applies the result on the UI
   thread, and removes the buffer from the in-flight set in a `finally`. `OperationCanceledException` is swallowed
   here and nowhere else.
4. The reading, on the thread pool, returns one of five outcomes:

   | Condition, in this order | Outcome |
   |---|---|
   | `now = DocumentFile.Stamp(path)` is `null` | `Missing` |
   | `now == known` | `Unchanged` |
   | `dirty` and `known` is `null` | `Unchanged` |
   | `dirty` | `ChangedUnderEdits` |
   | `now` equals the stamp of the last failed read | `Unchanged` |
   | `DocumentFile.ReadAsync(path, encoding, token)` succeeds | `Read`, with the content and `TextSplice.Between(snapshot.Text, content.Text)` |
   | it throws `IOException` or `UnauthorizedAccessException` | `Unreadable`, with `now` and the exception |

5. Applying, on the UI thread. First: return when stopped, when the buffer is no longer in `registry.Documents`, or
   when its `FilePath` is no longer `path` (`DocumentRegistry.PathComparison`). Then:
   - `Unchanged` → `document.IsChangedOnDisk = false`.
   - `Missing` → nothing.
   - `ChangedUnderEdits` → *flag* (below).
   - `Read` → when `document.IsDirty`: *flag*. Else when
     `snapshot.Version.CompareAge(document.Document.Version) != 0`: nothing (the next tick reads again). Else
     forget the failed stamp and call `document.ApplyDiskChange(content, change)`.
   - `Unreadable` → remember `now` as the failed stamp; log at `Warning` with the exception; show
     `$"{document.Title} changed on disk and could not be read again: {failure.Message}"`.
   - *flag*: when `IsChangedOnDisk` is `false`, set it and show
     `$"{document.Title} changed on disk. It is not reloaded while it has unsaved changes."`. When already `true`,
     nothing: one message per change of state.
   Messages go through `StatusMessages.Show`. A refresh that succeeds shows and logs nothing.
6. `ServiceCollectionExtensions.AddShell`: `services.AddSingleton<DiskChangeWatcher>();` beside the
   `DocumentRegistry` registration. `TimeProvider` is already registered there.
7. `EditorLifecycle`: new constructor parameter `DiskChangeWatcher diskChanges` (after `autosave`).
   `StartAsync` calls `_diskChanges.Start()` just before `_autosave.Start(…)`. `WindowClosed()` calls
   `_diskChanges.Stop()` too. Update the class summary: the open files are followed while the editor runs.
8. Tests' infrastructure: `EditorHarness` builds
   `DiskChanges = new DiskChangeWatcher(Registry, StatusLine, Clock, NullLogger<DiskChangeWatcher>.Instance)`,
   passes it to `EditorLifecycle`, exposes it, and disposes it first. `CompositionRootTests`: add
   `[InlineData(typeof(DiskChangeWatcher))]`.
9. Tests: create `tests/Enigma.TextEditor.Desktop.UnitTests/Services/DiskChangeWatcherTests.cs`. Real files in
   `harness.Folder`, changed with `File.AppendAllText` / `File.WriteAllText`; each check is
   `await harness.DiskChanges.CheckNowAsync()` inside `fixture.RunAsync`:
   - a clean buffer whose file is appended to → the buffer's text is the file's, not dirty,
     `DiskStamp == DocumentFile.Stamp(path)`;
   - an unchanged file → `Refreshed` is not raised;
   - a rewrite of the same length with `File.SetLastWriteTimeUtc` two seconds later → refreshed;
   - a file made shorter → the buffer's text is the file's;
   - a dirty buffer whose file is appended to → its text is the user's, `IsChangedOnDisk` is `true`, the status line
     contains `changed on disk`; after `StatusLine.Show(null)` a second check shows nothing;
   - the same, then `document.Document.UndoStack.Undo()` and a check → refreshed, `IsChangedOnDisk` is `false`;
   - a deleted file → text kept, `harness.Messages.Errors` empty, no status; created again with other text →
     refreshed;
   - after `harness.Workspace.SaveAsync(document)` → a check raises no `Refreshed` and `CanUndo` is still `true`;
   - a file grown past the limit (`FileStream.SetLength(DocumentFile.MaximumBytes + 1)`) → text kept, the status
     line names the file, no error dialog; a second check shows nothing;
   - a buffer reopened as `TextEncodings.Windows1252`, then the byte `0xE9` appended → the text ends with `é` and
     `document.Encoding` is still Windows-1252;
   - a buffer from `CreateForMissingFile`, then the file written → the buffer shows its text;
   - a hex tab and an untitled buffer open → `CheckNowAsync` completes and changes nothing;
   - the clock: `Start()`, append, `harness.Clock.Advance(DiskChangeWatcher.Interval)`,
     `UiWait.UntilAsync(text is the file's)`; after `Stop()`, another append and advance, `UiWait.SettleAsync()` →
     text unchanged;
   - the lifecycle: `IsRunning` after `Lifecycle.StartAsync(…)`, not after `Lifecycle.WindowClosed()`.
   And one in `DiskRefreshViewTests.cs`: window shown, caret at the end, the file appended to on disk, one check →
   the editor shows the new text with the caret at its end.

### Acceptance criteria

- A clean buffer whose file another handle appends to shows the file's text after one check, on the clock too.
- A buffer with unsaved changes keeps its text, is flagged, and one status message says so.
- The editor's own save causes no refresh.
- A deleted file, a locked file and a file past 32 MB leave the buffer as it is, with no error dialog.
- No file is read while its stamp is unchanged (the `Refreshed` counter of the unchanged test stays at zero).
- `DiskChangeWatcher` resolves from the container (`CompositionRootTests`).
- Zero warnings; the suite is green against the baseline.

### Manual checks for the user (not part of the Definition of Done)

- Linux: `while true; do date >> /tmp/live.log; sleep 0.2; done`, open `/tmp/live.log`, press `G`: the view follows.
  Select lines in the middle: the selection stays and the view does not move.
- Windows: the same with a program that keeps the log open while writing it (a PowerShell `StreamWriter` with
  `AutoFlush`). If the tab only updates when the writer closes the file, the size by path is stale there, and
  `DocumentFile.Stamp` has to read the size through a handle instead: report it, do not work around it in this item.

## PHASE05 — Ask before saving over a change

**Status:** TODO

### Steps

1. `DocumentService`: new constructor parameter `IConfirmationPrompt confirm` (after `binary`), kept in `_confirm`.
   `EditorHarness` passes its `Confirm`. The container already registers `IConfirmationPrompt`.
2. Add a private `Task<bool> MayOverwriteAsync(DocumentViewModel document, string fullPath)`:
   - `true` when `document.DiskStamp` is `null`, or when `fullPath` is not the buffer's own `FilePath`
     (`DocumentRegistry.PathComparison`): a *Save As* elsewhere is the save picker's business;
   - `FileStamp? now = await Task.Run(() => DocumentFile.Stamp(fullPath));`
   - `true` when `now` is `null` (the file is gone: it is written anew) or equals `document.DiskStamp`;
   - otherwise the answer of
     ```csharp
     _confirm.ConfirmAsync(
         "This file has changed on disk",
         $"{Path.GetFileName(fullPath)} was changed by another program after it was read. "
         + "Saving replaces what it holds now with your text.",
         "Overwrite");
     ```
3. `WriteAsync`: the first statement inside the `try` is
   `if (!await MayOverwriteAsync(document, fullPath)) { return false; }`. No error dialog for a refusal. Every save
   goes through here: `Ctrl+S`, `:w`, *Save All*, the save of a close.
4. Tests in `DocumentServiceTests.cs` (`harness.Confirm.Answers`, `harness.Confirm.Asked`):
   - an edited buffer whose file was appended to, answer `true` → asked once with that title, the file holds the
     buffer's text, `DiskStamp == DocumentFile.Stamp(path)`, `IsChangedOnDisk` is `false`;
   - the same, answer `false` → `SaveAsync` returns `false`, the file holds the other program's text, the buffer is
     still dirty, `harness.Messages.Errors` is empty;
   - a file not changed → not asked;
   - a deleted file → not asked, and written again;
   - a buffer restored with unsaved text (`DiskStamp` is `null`) → not asked;
   - `SaveAsAsync(document, otherPath)` → not asked.

### Acceptance criteria

- Saving a buffer whose file changed since it was read or written asks once; *Overwrite* writes, anything else
  writes nothing and leaves the buffer dirty.
- A save with no change on disk, a save of a file that is gone, and a *Save As* to another path ask nothing.
- Every existing save test still passes (`DocumentServiceTests`, `UnsavedChangesTests`, `HotExitTests`,
  `ExCommandHandlerTests`).
- Zero warnings; the suite is green against the baseline.

## Out of scope

- Hex tabs: the hex view keeps showing the file as it was when opened.
- `FileSystemWatcher` and any other operating-system notification.
- Reading only the bytes added to a file instead of the whole file.
- Files larger than `DocumentFile.MaximumBytes`.
- A setting to turn the feature off, a per-tab *follow* switch, a *Reload* command and `:e!`.
- Keeping the undo history across a refresh.
- Comparing or merging unsaved changes with the file's new text.
- A mark on the tab for a file that changed or was deleted on disk.
- Refreshing the explorer's tree when files appear or go.
- Keeping `DiskStamp` or `IsChangedOnDisk` in the session.
- `README.md`, `RELEASENOTES.md` and the version: they are the next release item's.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Type | `FEATURE`, five phases | New behaviour across Core, the buffer, the view and a service; each phase is one reviewable commit and ships safely alone | One phase (too large to review); `BUG` |
| How a change is noticed | Polling size and write time by path, every 500 ms | Works for a log its writer keeps open on Windows, on network paths and on Linux alike; one mechanism; testable on the manual clock | `FileSystemWatcher` (silent on Windows until the writer closes the file, inotify limits, no network paths, flaky tests); a watcher plus polling (two mechanisms for a 500 ms gain) |
| Interval | 500 ms | A stat per open file is negligible; half a second reads as live | 1 s (visibly late when debugging against a log); 100 ms (no visible gain) |
| Stamp | Length and last write time, by path, link followed | Never opens the file, so no other program is kept out of it; a linked file is followed to its target | A handle per check (can make another program's exclusive open fail); hashing the content (reads the file every tick) |
| How much is read | The whole file, off the UI thread, then one splice | One code path for appends, rewrites and truncations; the 32 MB limit bounds the cost | Reading only the added bytes (a character or a CR LF pair cut at the boundary, and a rewrite in place goes unseen) |
| Encoding of a refresh | The buffer's own; detection only when it never read its file | *Reopen with Encoding* must survive a refresh, as it survives a session | Detecting again each time (flips an encoding the user chose) |
| How the text is updated | `Document.Replace` of the differing run | AvaloniaEdit then keeps caret, selection and anchors by itself | `Document.Text = …` (loses all three) |
| Undo history | Cleared by a refresh that changes text | `ApplyReload` already decided it; an undo would otherwise make the buffer differ from its file and stop the following | Keeping the refresh as an undo step (VS Code, Vim's `undoreload`): each append of a followed log would add an entry holding its text |
| "At the end of the file" | The caret is on the last line | What `G` and `Ctrl+End` both give; with Vim on, a caret cannot sit after the last character | The exact end offset (never true in Vim normal mode on a line without a line break); the scroll position alone (a caret left behind makes the next Vim motion jump back) |
| Scrolling while scrolled away | Not scrolled; the caret still keeps to the end | Looking back a few lines with the wheel must not be undone twice a second; narrower than the draft's rule, never wider | Scrolling whenever the caret is at the end (VS Code's behaviour, a known annoyance) |
| A tab not showing | Comes back at the end if it was left there and the text grew | Otherwise following stops at every tab switch | Leaving it where it was |
| Vim visual mode | Kept when the change is after the selection, reset otherwise | The draft's case (selecting while a log grows) is kept; an anchor before a rewrite cannot be trusted | Always reset (breaks the draft's case); re-adopting the moved selection (more engine surface for a rare case) |
| Vim insert mode | The session ends (normal mode) | The undo stack cannot be cleared inside its open group (BUG-375B); a clean buffer in insert mode is rare | Skipping the refresh while in insert mode (the buffer cannot tell) |
| Unsaved changes | Buffer kept, flagged, one status message; refreshed once clean | No change of the user's is ever lost without asking | A dialog at each change (a log would raise one twice a second); merging |
| Saving over a change | Asked, with *Overwrite* (PHASE05) | The feature makes the editor responsible for knowing the file moved on; writing over it silently loses the other program's work | No question (the behaviour before this item); a compare view |
| Deleted file | Buffer kept, no message; followed again if the file returns | A rotated log is deleted and created again; emptying the buffer would lose what was being read | Closing the tab; a dialog |
| Unreadable or too large | Buffer kept, one status message, tried again at the next change | Not a failure of anything the user did; no dialog while they work | An error dialog; retrying every tick (a log line twice a second) |
| Hex tabs | Not followed | The hex source fixes its length at open; a growing dump is another feature | Extending the byte source now |
| Setting | None | VS Code has none for a clean file; no option is the least to maintain | An option on the Files page |
| `DiskChangeWatcher` shape | Concrete singleton on a `TimeProvider` timer, started by `EditorLifecycle` | The codebase's own pattern (`SessionAutosave`) wins over the house default of a `BackgroundService` | `BackgroundService`; an interface with one implementation |
| Cancellation | `DocumentFile.ReadAsync` gets the watcher's token; `CheckNowAsync` takes none | Core propagates tokens; Desktop services take none (`IDocumentService`, `SessionAutosave`) | A token on every Desktop method |
| `DocumentService` gets an eighth dependency | Accepted | It owns every question a read or a write asks; splitting it is its own item | A separate save-guard service wrapped round it |
| Documentation | XML docs on every new member; README and release notes left to the release item | That is how every item before this one did it | A README paragraph in this item |

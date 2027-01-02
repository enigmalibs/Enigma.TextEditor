# Roadmap

Registry of every tracked work item in Enigma.TextEditor. Full details live in `docs/plan/<ID>.md`;
completion records live in `docs/done/<ID>.md`.

| ID               | Title                                    | Status      | Plan                          |
|------------------|------------------------------------------|-------------|-------------------------------|
| FEATURE-55D7     | Text editor foundation                   | DONE        | docs/plan/FEATURE-55D7.md     |
| - PHASE01        | Solution scaffold & app shell            | DONE        | (in FEATURE-55D7.md)          |
| - PHASE02        | Vim engine port                          | DONE        | (in FEATURE-55D7.md)          |
| - PHASE03        | Text file I/O                            | DONE        | (in FEATURE-55D7.md)          |
| FEATURE-3EE8     | Editor panes, tabs & files               | DONE        | docs/plan/FEATURE-3EE8.md     |
| - PHASE01        | Editor pane & tabs                       | DONE        | (in FEATURE-3EE8.md)          |
| - PHASE02        | Unsaved changes & startup args           | DONE        | (in FEATURE-3EE8.md)          |
| - PHASE03        | Vim integration & ex requests            | DONE        | (in FEATURE-3EE8.md)          |
| - PHASE04        | Syntax highlighting & language           | DONE        | (in FEATURE-3EE8.md)          |
| FEATURE-04BC     | Multi-split panes                        | DONE        | docs/plan/FEATURE-04BC.md     |
| - PHASE01        | Layout tree & split host                 | DONE        | (in FEATURE-04BC.md)          |
| - PHASE02        | Vim window commands & shared state       | DONE        | (in FEATURE-04BC.md)          |
| FEATURE-5731     | Vim search highlight                     | DONE        | docs/plan/FEATURE-5731.md     |
| FEATURE-316E     | Encoding, EOL & indent tools             | DONE        | docs/plan/FEATURE-316E.md     |
| - PHASE01        | Encoding tools                           | DONE        | (in FEATURE-316E.md)          |
| - PHASE02        | Line-ending & indentation tools          | DONE        | (in FEATURE-316E.md)          |
| FEATURE-3AE6     | Read-only hex viewer                     | DONE        | docs/plan/FEATURE-3AE6.md     |
| - PHASE01        | Hex view                                 | DONE        | (in FEATURE-3AE6.md)          |
| - PHASE02        | Binary prompt & reopen as hex            | DONE        | (in FEATURE-3AE6.md)          |
| FEATURE-6BB4     | Settings & Help menus                    | DONE        | docs/plan/FEATURE-6BB4.md     |
| FEATURE-37E4     | Open files by drag and drop              | DONE        | docs/plan/FEATURE-37E4.md     |
| FEATURE-08A7     | Application icon                         | DONE        | docs/plan/FEATURE-08A7.md     |
| FEATURE-12AF     | Help dialog & ex abbreviations           | DONE        | docs/plan/FEATURE-12AF.md     |
| - PHASE01        | Ex command abbreviations                 | DONE        | (in FEATURE-12AF.md)          |
| - PHASE02        | Key bindings help dialog                 | DONE        | (in FEATURE-12AF.md)          |
| BUG-52A2         | Empty pane after closing a split         | DONE        | docs/plan/BUG-52A2.md         |
| BUG-1529         | False highlighting error on close        | DONE        | docs/plan/BUG-1529.md         |
| BUG-0D06         | Status bar button text too high          | DONE        | docs/plan/BUG-0D06.md         |
| FEATURE-5F2B     | Pane focus with gh, gj, gk, gl           | DONE        | docs/plan/FEATURE-5F2B.md     |
| FEATURE-4EAA     | :enew and :enew!                         | DONE        | docs/plan/FEATURE-4EAA.md     |
| FEATURE-6500     | :e opens the file dialog                 | DONE        | docs/plan/FEATURE-6500.md     |
| FEATURE-4A9A     | Split opens a new document               | DONE        | docs/plan/FEATURE-4A9A.md     |
| FEATURE-5D83     | Editor context menu                      | DONE        | docs/plan/FEATURE-5D83.md     |
| FEATURE-21A7     | Vim shortcuts in menus                   | DONE        | docs/plan/FEATURE-21A7.md     |
| FEATURE-8F24     | Release 1.0.0                            | DONE        | docs/plan/FEATURE-8F24.md     |
| - PHASE01        | README & SECURITY.md                     | DONE        | (in FEATURE-8F24.md)          |
| - PHASE02        | Version 1.0.0, notes & runbook           | DONE        | (in FEATURE-8F24.md)          |
| FEATURE-7F58     | Linux installer                          | DONE        | docs/plan/FEATURE-7F58.md     |
| FEATURE-5301     | Release 1.1.0                            | DONE        | docs/plan/FEATURE-5301.md     |
| FEATURE-4217     | Dropped file replaces a new tab          | DONE        | docs/plan/FEATURE-4217.md     |
| FEATURE-3546     | Editor minimap                           | DONE        | docs/plan/FEATURE-3546.md     |
| - PHASE01        | Minimap beside the editor                | DONE        | (in FEATURE-3546.md)          |
| - PHASE02        | Minimap or scrollbar setting             | DONE        | (in FEATURE-3546.md)          |
| BUG-4A17         | Colours missing after a scroll           | ABANDONED   | docs/plan/BUG-4A17.md         |
| FEATURE-2F9C     | :set for the status bar items            | DONE        | docs/plan/FEATURE-2F9C.md     |
| - PHASE01        | Indentation options                      | DONE        | (in FEATURE-2F9C.md)          |
| - PHASE02        | ff, fenc, bomb and ft                    | DONE        | (in FEATURE-2F9C.md)          |
| FEATURE-684E     | :q on the last tab keeps the app         | DONE        | docs/plan/FEATURE-684E.md     |
| FEATURE-2860     | Quick pane and tab keys                  | DONE        | docs/plan/FEATURE-2860.md     |
| - PHASE01        | g=, g+, g-, g>, g<, gt, gT               | DONE        | (in FEATURE-2860.md)          |
| - PHASE02        | Configurable resize step                 | DONE        | (in FEATURE-2860.md)          |
| FEATURE-1FBE     | Dialog keyboard focus                    | DONE        | docs/plan/FEATURE-1FBE.md     |
| FEATURE-7D6B     | Status bar gives focus back              | DONE        | docs/plan/FEATURE-7D6B.md     |
| FEATURE-5D8B     | About dialog like GitClient              | DONE        | docs/plan/FEATURE-5D8B.md     |
| FEATURE-2B84     | Release 1.2.0                            | DONE        | docs/plan/FEATURE-2B84.md     |
| FEATURE-216A     | Space leader: move the pane splitter     | DONE        | docs/plan/FEATURE-216A.md     |
| FEATURE-3F16     | Release 1.3.0                            | DONE        | docs/plan/FEATURE-3F16.md     |
| BUG-09C2         | Space rj/rk move the bar inverted        | DONE        | docs/plan/BUG-09C2.md         |
| FEATURE-6622     | Release 1.4.0                            | DONE        | docs/plan/FEATURE-6622.md     |
| BUG-7624         | Text hidden under minimap/scrollbar      | DONE        | docs/plan/BUG-7624.md         |
| FEATURE-003A     | Preferences dialog & fonts               | DONE        | docs/plan/FEATURE-003A.md     |
| - PHASE01        | Preferences dialog                       | DONE        | (in FEATURE-003A.md)          |
| - PHASE02        | Editor font family & size                | DONE        | (in FEATURE-003A.md)          |
| FEATURE-2A5C     | Release 1.5.0                            | DONE        | docs/plan/FEATURE-2A5C.md     |
| FEATURE-856D     | Icon rail & settings page                | DONE        | docs/plan/FEATURE-856D.md     |
| - PHASE01        | Icon rail and settings page              | DONE        | (in FEATURE-856D.md)          |
| - PHASE02        | Files page follows the editor            | DONE        | (in FEATURE-856D.md)          |
| FEATURE-0242     | New settings defaults                    | DONE        | docs/plan/FEATURE-0242.md     |
| FEATURE-0D4A     | First-run setup dialog                   | DONE        | docs/plan/FEATURE-0D4A.md     |
| FEATURE-4362     | Release 1.6.0                            | DONE        | docs/plan/FEATURE-4362.md     |
| BUG-78F9         | Readable colours in the dark theme       | DONE        | docs/plan/BUG-78F9.md         |
| - PHASE01        | Link colours                             | DONE        | (in BUG-78F9.md)              |
| - PHASE02        | Settings hints and hex row               | DONE        | (in BUG-78F9.md)              |
| FEATURE-AEBF     | Release 1.7.0                            | DONE        | docs/plan/FEATURE-AEBF.md     |
| FEATURE-9A03     | New application icon                     | DONE        | docs/plan/FEATURE-9A03.md     |
| FEATURE-3C6D     | Release 1.8.0                            | DONE        | docs/plan/FEATURE-3C6D.md     |
| FEATURE-4092     | App icon in the output directory         | DONE        | docs/plan/FEATURE-4092.md     |
| FEATURE-452D     | Catch unhandled exceptions               | DONE        | docs/plan/FEATURE-452D.md     |
| - PHASE01        | Error policy and process hooks           | DONE        | (in FEATURE-452D.md)          |
| - PHASE02        | Error dialog and wiring                  | DONE        | (in FEATURE-452D.md)          |
| - PHASE03        | Fire-and-forget tasks reach the net      | DONE        | (in FEATURE-452D.md)          |
| FEATURE-84C3     | Windows and Linux publish scripts        | DONE        | docs/plan/FEATURE-84C3.md     |
| FEATURE-8EDF     | Release 1.9.0                            | DONE        | docs/plan/FEATURE-8EDF.md     |
| FEATURE-9F56     | Move tabs between panes                  | DONE        | docs/plan/FEATURE-9F56.md     |
| - PHASE01        | Space m keys move the tab                | DONE        | (in FEATURE-9F56.md)          |
| - PHASE02        | Drag a tab onto another pane             | DONE        | (in FEATURE-9F56.md)          |
| FEATURE-7B55     | Open files in the running instance       | DONE        | docs/plan/FEATURE-7B55.md     |
| - PHASE01        | Instance pipe and pointer file           | DONE        | (in FEATURE-7B55.md)          |
| - PHASE02        | Forward launches to the open window      | DONE        | (in FEATURE-7B55.md)          |
| BUG-5A45         | Tab drag shows the refusal cursor        | DONE        | docs/plan/BUG-5A45.md         |
| - PHASE01        | A tab drag the pane runs itself          | DONE        | (in BUG-5A45.md)              |
| - PHASE02        | Escape cancels a tab drag                | DONE        | (in BUG-5A45.md)              |
| - PHASE03        | Highlight the pane a tab drops on        | DONE        | (in BUG-5A45.md)              |
| FEATURE-2448     | Release 1.10.0                           | DONE        | docs/plan/FEATURE-2448.md     |
| FEATURE-9E4A     | Drop a tab on an edge to split           | DONE        | docs/plan/FEATURE-9E4A.md     |
| - PHASE01        | Split a pane with a moved tab            | DONE        | (in FEATURE-9E4A.md)          |
| - PHASE02        | Edge drop zones and their hint           | DONE        | (in FEATURE-9E4A.md)          |
| FEATURE-1CC6     | Release 1.11.0                           | DONE        | docs/plan/FEATURE-1CC6.md     |
| FEATURE-A198     | Font size picker in the status bar       | DONE        | docs/plan/FEATURE-A198.md     |
| FEATURE-B751     | Drop files on a pane edge to split       | DONE        | docs/plan/FEATURE-B751.md     |
| - PHASE01        | Split a pane for dropped files           | DONE        | (in FEATURE-B751.md)          |
| - PHASE02        | File drop zones and their hint           | DONE        | (in FEATURE-B751.md)          |
| FEATURE-C188     | Release 1.12.0                           | DONE        | docs/plan/FEATURE-C188.md     |
| FEATURE-4107     | New tab on a tab strip double-click      | DONE        | docs/plan/FEATURE-4107.md     |
| BUG-74B6         | Wheel does not scroll the tab strip      | DONE        | docs/plan/BUG-74B6.md         |
| FEATURE-F0CE     | File explorer on the files page          | DONE        | docs/plan/FEATURE-F0CE.md     |
| - PHASE01        | Folder tree model                        | DONE        | (in FEATURE-F0CE.md)          |
| - PHASE02        | Explorer panel and its toggle            | DONE        | (in FEATURE-F0CE.md)          |
| - PHASE03        | New file and new folder                  | DONE        | (in FEATURE-F0CE.md)          |
| - PHASE04        | Rename files and folders                 | DONE        | (in FEATURE-F0CE.md)          |
| - PHASE05        | Delete files and folders                 | DONE        | (in FEATURE-F0CE.md)          |
| FEATURE-6D39     | Release 1.13.0                           | DONE        | docs/plan/FEATURE-6D39.md     |
| FEATURE-3266     | New icon set without the tile            | DONE        | docs/plan/FEATURE-3266.md     |
| FEATURE-37C9     | Windows MSI build script                 | DONE        | docs/plan/FEATURE-37C9.md     |
| - PHASE01        | Vendor the Enigma.Msi worker             | DONE        | (in FEATURE-37C9.md)          |
| - PHASE02        | The buildmsi script                      | DONE        | (in FEATURE-37C9.md)          |
| FEATURE-5920     | Release 1.14.0                           | DONE        | docs/plan/FEATURE-5920.md     |
| FEATURE-FF51     | Icon set filling the frame (final3)      | DONE        | docs/plan/FEATURE-FF51.md     |
| FEATURE-1B68     | Release 1.15.0                           | DONE        | docs/plan/FEATURE-1B68.md     |
| BUG-375B         | Ctrl+Z in insert mode crashes            | DONE        | docs/plan/BUG-375B.md         |
| FEATURE-97A6     | Release 1.16.0                           | DONE        | docs/plan/FEATURE-97A6.md     |
| BUG-B026         | Find and replace panel with vim on       | DONE        | docs/plan/BUG-B026.md         |
| - PHASE01        | Ctrl+F and Ctrl+H open in every mode     | DONE        | (in BUG-B026.md)              |
| - PHASE02        | The panel's keys are its own             | DONE        | (in BUG-B026.md)              |
| - PHASE03        | Tab from find to replace field           | DONE        | (in BUG-B026.md)              |
| BUG-47C2         | Mouse clicks in vim normal mode          | DONE        | docs/plan/BUG-47C2.md         |
| - PHASE01        | Click past a line end in normal mode     | DONE        | (in BUG-47C2.md)              |
| - PHASE02        | Double-click selects in visual mode      | DONE        | (in BUG-47C2.md)              |
| FEATURE-8AEF     | Release 1.17.0                           | DONE        | docs/plan/FEATURE-8AEF.md     |
| BUG-C6A9         | Ctrl+Y does not redo                     | DONE        | docs/plan/BUG-C6A9.md         |
| FEATURE-34A1     | Restore the previous session             | DONE        | docs/plan/FEATURE-34A1.md     |
| - PHASE01        | Session file and its lock                | DONE        | (in FEATURE-34A1.md)          |
| - PHASE02        | Capture and restore tabs and splits      | DONE        | (in FEATURE-34A1.md)          |
| - PHASE03        | Restore the session at start             | DONE        | (in FEATURE-34A1.md)          |
| - PHASE04        | Keep unsaved changes on exit             | DONE        | (in FEATURE-34A1.md)          |
| FEATURE-EF88     | Release 1.18.0                           | DONE        | docs/plan/FEATURE-EF88.md     |
| FEATURE-BE30     | Hex selection and copy menu              | DONE        | docs/plan/FEATURE-BE30.md     |
| - PHASE01        | Selection model and copy formats         | DONE        | (in FEATURE-BE30.md)          |
| - PHASE02        | Paint the selection in both columns      | DONE        | (in FEATURE-BE30.md)          |
| - PHASE03        | Select bytes with the mouse              | DONE        | (in FEATURE-BE30.md)          |
| - PHASE04        | Copy context menu                        | DONE        | (in FEATURE-BE30.md)          |
| FEATURE-2BFB     | :set lang opens the language picker      | DONE        | docs/plan/FEATURE-2BFB.md     |
| FEATURE-A47C     | Zoom with Ctrl+wheel and pinch           | DONE        | docs/plan/FEATURE-A47C.md     |
| - PHASE01        | Ctrl+wheel zoom                          | DONE        | (in FEATURE-A47C.md)          |
| - PHASE02        | Touchpad pinch gesture                   | DONE        | (in FEATURE-A47C.md)          |
| FEATURE-F4F8     | Release 1.19.0                           | DONE        | docs/plan/FEATURE-F4F8.md     |
| FEATURE-768C     | Explorer folder in the session           | DONE        | docs/plan/FEATURE-768C.md     |
| FEATURE-4158     | Save the session every 5 seconds         | DONE        | docs/plan/FEATURE-4158.md     |
| - PHASE01        | Background session writer                | DONE        | (in FEATURE-4158.md)          |
| - PHASE02        | Autosave from start to close             | DONE        | (in FEATURE-4158.md)          |
| FEATURE-96BA     | Release 1.20.0                           | DONE        | docs/plan/FEATURE-96BA.md     |
| CODE-REVIEW-0734 | Review 2026-11-19: high & medium fixes   | DONE        | docs/plan/CODE-REVIEW-0734.md |
| - PHASE01        | [High] Pipe stalls on an unknown client  | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE02        | [Medium] UI tests wait on conditions (1) | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE03        | [Medium] UI tests wait on conditions (2) | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE04        | [Medium] Log explorer operation failures | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE05        | [Medium] Early exceptions to a file      | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE06        | [Medium] Save documents atomically       | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE07        | [Medium] Hex copy moves to the tab model | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE08        | [Medium] Radio menus as choice lists     | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE09        | [Medium] Command handlers from DI        | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE10        | [Medium] Start-up lifecycle service      | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE11        | [Medium] Workspace session service       | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE12        | [Medium] File intake out of workspace    | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE13        | [Medium] Split the pane view code-behind | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE14        | [Medium] Vim command line out of engine  | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE15        | [Medium] Vim visual mode out of engine   | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE16        | [Medium] Vim repeat and macros out       | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE17        | [Medium] Key tables out of the parser    | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE18        | [Medium] Unsaved text in side files      | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE19        | [Medium] Autosave writes changed text    | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE20        | [Medium] File I/O off the UI thread      | DONE        | (in CODE-REVIEW-0734.md)      |
| - PHASE21        | [Medium] UI tests wait on conditions (3) | DONE        | (in CODE-REVIEW-0734.md)      |
| FEATURE-6C0E     | Release 1.21.0                           | DONE        | docs/plan/FEATURE-6C0E.md     |
| BUG-E8C8         | Ctrl+A enters visual line mode           | DONE        | docs/plan/BUG-E8C8.md         |
| - PHASE01        | Ctrl+A key enters visual line mode       | DONE        | (in BUG-E8C8.md)              |
| - PHASE02        | Select All menus go through vim          | DONE        | (in BUG-E8C8.md)              |
| FEATURE-BA57     | Release 1.22.0                           | DONE        | docs/plan/FEATURE-BA57.md     |
| BUG-E344         | Open files held by other programs        | DONE        | docs/plan/BUG-E344.md         |
| - PHASE01        | Read files other programs hold           | DONE        | (in BUG-E344.md)              |
| - PHASE02        | Clear message for exclusive locks        | DONE        | (in BUG-E344.md)              |
| FEATURE-8AB7     | Release 1.23.0                           | DONE        | docs/plan/FEATURE-8AB7.md     |
| FEATURE-C6A8     | Copy paths & tab context menu            | DONE        | docs/plan/FEATURE-C6A8.md     |
| - PHASE01        | Copy paths from the explorer             | DONE        | (in FEATURE-C6A8.md)          |
| - PHASE02        | Tab context menu                         | DONE        | (in FEATURE-C6A8.md)          |
| BUG-B555         | Mouse selections enter visual mode       | DONE        | docs/plan/BUG-B555.md         |
| - PHASE01        | Drag & Shift+click go visual             | DONE        | (in BUG-B555.md)              |
| - PHASE02        | Menu edits & drags respect vim           | DONE        | (in BUG-B555.md)              |
| BUG-5FB9         | Colours missing after open or scroll     | DONE        | docs/plan/BUG-5FB9.md         |
| - PHASE01        | Own the TextMate wiring                  | DONE        | (in BUG-5FB9.md)              |
| - PHASE02        | Redraw tokens that land on screen        | DONE        | (in BUG-5FB9.md)              |
| FEATURE-FCEE     | Release 1.24.0                           | DONE        | docs/plan/FEATURE-FCEE.md     |
| FEATURE-594A     | Follow files changed on disk             | DONE        | docs/plan/FEATURE-594A.md     |
| - PHASE01        | File stamps and text splices             | DONE        | (in FEATURE-594A.md)          |
| - PHASE02        | Buffers take a disk change in place      | DONE        | (in FEATURE-594A.md)          |
| - PHASE03        | Views keep their place or follow         | DONE        | (in FEATURE-594A.md)          |
| - PHASE04        | Watch the open files                     | DONE        | (in FEATURE-594A.md)          |
| - PHASE05        | Ask before saving over a change          | DONE        | (in FEATURE-594A.md)          |
| FEATURE-614D     | Release 1.25.0                           | DONE        | docs/plan/FEATURE-614D.md     |
| FEATURE-EEB0     | Enigma.Avalonia.Desktop 1.4.0            | DONE        | docs/plan/FEATURE-EEB0.md     |
| FEATURE-D6A2     | Update the other NuGet packages          | DONE        | docs/plan/FEATURE-D6A2.md     |
| CODE-REVIEW-08A9 | [Critical] Unread session overwritten    | DONE        | docs/plan/CODE-REVIEW-08A9.md |
| CODE-REVIEW-2C4E | [High] Default font not monospace        | DONE        | docs/plan/CODE-REVIEW-2C4E.md |
| CODE-REVIEW-D991 | [High] Close during start loses session  | DONE        | docs/plan/CODE-REVIEW-D991.md |
| CODE-REVIEW-B828 | [High] :w {file} overwrites unasked      | DONE        | docs/plan/CODE-REVIEW-B828.md |
| CODE-REVIEW-35DA | [High] Vim commands split emoji          | DONE        | docs/plan/CODE-REVIEW-35DA.md |
| CODE-REVIEW-65AC | [High] Restored text overwrites a file   | DONE        | docs/plan/CODE-REVIEW-65AC.md |
| CODE-REVIEW-6E2C | [Medium] Counted search rescans the text | DONE        | docs/plan/CODE-REVIEW-6E2C.md |
| CODE-REVIEW-D2D1 | [Medium] Timed-out pattern stays drawn   | DONE        | docs/plan/CODE-REVIEW-D2D1.md |
| CODE-REVIEW-4791 | [Medium] Long file names cannot be saved | DONE        | docs/plan/CODE-REVIEW-4791.md |
| CODE-REVIEW-367B | [Medium] Tab scroll position is lost     | DONE        | docs/plan/CODE-REVIEW-367B.md |
| CODE-REVIEW-88AA | [Medium] Reopen with encoding drops text | DONE        | docs/plan/CODE-REVIEW-88AA.md |
| CODE-REVIEW-B615 | [Medium] Font list offers unusable faces | DONE        | docs/plan/CODE-REVIEW-B615.md |
| CODE-REVIEW-575D | [Medium] Terminate signal is ignored     | DONE        | docs/plan/CODE-REVIEW-575D.md |
| CODE-REVIEW-8601 | [Low] Static file I/O not documented     | DONE        | docs/plan/CODE-REVIEW-8601.md |
| CODE-REVIEW-5594 | [Low] Raw exception messages shown       | DONE        | docs/plan/CODE-REVIEW-5594.md |
| CODE-REVIEW-5B83 | [Low] Undisposed semaphore and token     | DONE        | docs/plan/CODE-REVIEW-5B83.md |
| CODE-REVIEW-EC35 | [Low] Failed moves leave stray files     | DONE        | docs/plan/CODE-REVIEW-EC35.md |
| CODE-REVIEW-E4CA | [Low] Invalid paths escape the handlers  | DONE        | docs/plan/CODE-REVIEW-E4CA.md |
| CODE-REVIEW-8F24 | [Low] Autosave can forget a newer save   | DONE        | docs/plan/CODE-REVIEW-8F24.md |
| CODE-REVIEW-125D | [Low] Desktop file I/O not cancellable   | DONE        | docs/plan/CODE-REVIEW-125D.md |
| CODE-REVIEW-D575 | [Low] Instance server runs outside host  | DONE        | docs/plan/CODE-REVIEW-D575.md |
| CODE-REVIEW-E5AF | [Low] Manual backing field in first run  | DONE        | docs/plan/CODE-REVIEW-E5AF.md |
| CODE-REVIEW-1350 | [Low] IsOwner takes the session lock     | DONE        | docs/plan/CODE-REVIEW-1350.md |
| CODE-REVIEW-E1AE | [Low] Stray doc comment in HexRowBlock   | DONE        | docs/plan/CODE-REVIEW-E1AE.md |
| CODE-REVIEW-0F05 | [Low] Heavy work on UI thread at start   | DONE        | docs/plan/CODE-REVIEW-0F05.md |
| CODE-REVIEW-4CAA | [Low] N% overflows on large counts       | DONE        | docs/plan/CODE-REVIEW-4CAA.md |
| CODE-REVIEW-304B | [Low] Size in too-large message is off   | DONE        | docs/plan/CODE-REVIEW-304B.md |
| CODE-REVIEW-3B96 | [Low] macOS path case handled two ways   | DONE        | docs/plan/CODE-REVIEW-3B96.md |
| FEATURE-7470     | Release 1.26.0                           | DONE        | docs/plan/FEATURE-7470.md     |
| FEATURE-99BC     | Markdown preview in a right panel        | DONE        | docs/plan/FEATURE-99BC.md     |
| - PHASE01        | Markdown blocks with positions           | DONE        | (in FEATURE-99BC.md)          |
| - PHASE02        | Markdown preview view                    | DONE        | (in FEATURE-99BC.md)          |
| - PHASE03        | Right panel & its openers                | DONE        | (in FEATURE-99BC.md)          |
| - PHASE04        | Checkboxes write the source              | DONE        | (in FEATURE-99BC.md)          |
| - PHASE05        | Links & local images                     | DONE        | (in FEATURE-99BC.md)          |
| FEATURE-9C73     | Hex view in the right panel              | DONE        | docs/plan/FEATURE-9C73.md     |
| - PHASE01        | Hex view on its own view-model           | DONE        | (in FEATURE-9C73.md)          |
| - PHASE02        | Bytes of the active document             | DONE        | (in FEATURE-9C73.md)          |
| - PHASE03        | Hex in the panel & its openers           | DONE        | (in FEATURE-9C73.md)          |
| FEATURE-89F5     | Release 1.27.0                           | DONE        | docs/plan/FEATURE-89F5.md     |
| FEATURE-8E40     | Minimap for the preview & hex view       | DONE        | docs/plan/FEATURE-8E40.md     |
| - PHASE01        | Shared minimap scrolling                 | DONE        | (in FEATURE-8E40.md)          |
| - PHASE02        | Minimap beside the hex rows              | DONE        | (in FEATURE-8E40.md)          |
| - PHASE03        | Minimap beside the preview               | DONE        | (in FEATURE-8E40.md)          |
| FEATURE-8652     | Enigma shell window                      | IN PROGRESS | docs/plan/FEATURE-8652.md     |
| - PHASE01        | Enigma.Avalonia.Desktop 1.6.0            | DONE        | (in FEATURE-8652.md)          |
| - PHASE02        | Shell window & menu bar                  | TODO        | (in FEATURE-8652.md)          |
| - PHASE03        | Title bar buttons                        | TODO        | (in FEATURE-8652.md)          |
| - PHASE04        | Shell navigation bar                     | TODO        | (in FEATURE-8652.md)          |
| - PHASE05        | Shell status bar                         | TODO        | (in FEATURE-8652.md)          |
| - PHASE06        | Shell settings                           | TODO        | (in FEATURE-8652.md)          |
| - PHASE07        | Shell section on the settings page       | TODO        | (in FEATURE-8652.md)          |
| FEATURE-B009     | Enigma editors for text fields           | TODO        | docs/plan/FEATURE-B009.md     |
| FEATURE-06A7     | Release 1.28.0                           | TODO        | docs/plan/FEATURE-06A7.md     |

> `BUG-4A17` abandoned — superseded by `BUG-5FB9` (same symptom, broader fix; the plan relied on a protected `ForceTokenization`), and its quarantined branch `bugfix/bug-4a17-scroll-colours` no longer exists.

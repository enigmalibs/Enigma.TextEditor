# Enigma.TextEditor

A cross-platform desktop text editor with **Vim key bindings**, built with [Avalonia 12](https://avaloniaui.net/),
[AvaloniaEdit](https://github.com/AvaloniaUI/AvaloniaEdit),
[Enigma.Avalonia.Desktop](https://www.nuget.org/packages/Enigma.Avalonia.Desktop) and
[Enigma.Icons.Avalonia](https://www.nuget.org/packages/Enigma.Icons.Avalonia).

> **What's new in 1.29** — the tooltips of the title bar and of the navigation bar open beside their item, and no longer
> take the click meant for it or for the next one. 1.28 brought a title bar of the window's own, with a button that
> switches between the light and the dark theme, one for the About dialog and one for the settings; and a *Shell*
> section on the settings page that lays the window out as you like: the menu bar below the title bar or in it, the navigation bar on any side, with small or large icons,
> with or without titles, and the title and the status bar shown or not. On Linux, the window has rounded corners.
> 1.27 brought a panel on the right of the panes that shows the document you are in, saved or not, as Markdown or
> as its bytes: open either from the status bar, the View menu or a right-click on the text. Ticking a checkbox in the
> Markdown preview writes its `x` in the text. Resize the panel, hide it for a moment, or close it with its ×. The
> minimap of the text now stands beside both, and beside the rows of a hex tab. 1.26 made your text
> safer: a session that cannot be read is set aside instead of overwritten,
> closing the window while the editor starts loses nothing, and `:w other.txt` and unsaved text brought back after a
> restart ask before they replace a file. Vim's commands treat an emoji as one character, a tab comes back where you
> had scrolled it, and Linux gets a monospace font by default. 1.25 brought an open file that another program changes
> being shown as it now is, without asking, so a log grows in its tab; the view staying where you are reading, or
> following the end of the file when the caret is on its last line; and unsaved changes never being replaced: saving
> over a file that changed meanwhile asks first. 1.24 brought copying the path of a file or a folder from the
> explorer's right-click menu, in full or from the explorer's folder; a menu on a right-click on a tab, to close it,
> the others, those to its right or all, copy its path or split it off; with Vim on, a selection made with the mouse
> being a visual selection, so the next key acts on it; and syntax colours no longer going missing after a file is
> opened or after a scroll. 1.23 brought opening a file
> another program has open, even while that program writes it, such as a log being written or a CSV open in a
> spreadsheet; and a file another program locks outright reported as locked, with what to do. 1.22 brought `Ctrl+A`,
> with Vim on, selecting the whole file in linewise visual mode, as `ggVG` does, so
> `Ctrl+A` then `c` replaces everything; the Edit menu's and the right-click Select All do the same. 1.21 brought saving
> that can no longer leave a file empty or cut short: the new contents are written beside it and put in its place in one
> step; the window keeps responding while files are read and written on a slow disk or a network path; and the session
> writes the text of an unsaved change only when it changed, in a file of its
> own. 1.20 brought the explorer coming back with the session, shown or hidden as you left it, with its folder; and
> the session kept every five seconds while the editor runs, so a crash loses no more than the last few seconds of
> typing. 1.19 brought the hex view selecting bytes, in the hex or the text column, and copying them
> as a hex string, as text or as an address range, from its right-click menu or with Ctrl+C; Ctrl+wheel and the
> touchpad's zoom gesture changing the font size; and `:set lang` opening the language list. 1.18 brought the
> previous session
> back: quitting keeps the tabs, the splits and every unsaved change, untitled documents included, without asking,
> and the next start brings them back as they were; and, with vim on, `Ctrl+Y` redoes in every mode, as the Edit
> menu says. 1.17 brought find and replace and the mouse with vim
> on: `Ctrl+F` and `Ctrl+H` open the find and replace panel in every mode, and you can type in it in every mode; a
> click past the end of a line puts the block on its last character, and a double-click selects a word in visual
> mode. 1.16 brought undo with vim on: `Ctrl+Z` in
> insert mode takes back what you typed and keeps you in insert mode, `Ctrl+Y` redoes, and the menus' Undo and Redo
> work in every mode. 1.15 brought the application icon filling its frame: the same editor window, drawn larger,
> everywhere the icon shows. 1.14 brought the icon without
> its dark tile, and a Windows installer: `packaging\windows\buildmsi.ps1`
> builds an MSI that installs the editor for all users, with a desktop and a program-menu shortcut, and replaces a
> version installed from an earlier MSI. 1.13 brought a file explorer on the left
> of the panes, shown with a button on the status bar, **View → Explorer** or Ctrl+Shift+E: open a folder, open its
> files with a double-click, and create, rename and delete files and folders, to the Recycle Bin or the trash after
> asking; a new tab on a double-click of the empty part of a tab strip; and the mouse wheel scrolling a strip too
> narrow for its tabs. 1.12 brought splitting a
> pane by dropping files from outside the editor near its edge, with the half they will take highlighted, and a font
> size button on the status bar. 1.11 brought splitting a pane by dropping a tab near its edge, its own pane
> included, with the half it will take highlighted. 1.10 brought moving a tab to
> another pane with `Space mh`, `mj`, `mk`, `ml`, or by dragging it there; and, for a file opened from the system while
> the editor is running, a tab in the window you used last instead of a second window. 1.9 brought a dialog for an error that nothing else handles, with details to copy for a bug report,
> while the editor keeps running; the icon beside the executable as `app.ico`; and one script per platform to publish
> the editor. 1.8 brought a new application icon, an editor window with a green block cursor and a status-bar
> mode pill, in ten sizes on Windows and eight in the Linux icon theme. 1.7 brought colours that read in the dark theme: links
> (URLs and e-mail addresses) in a lighter blue instead of pure blue, the settings page's descriptions a step brighter,
> and the hex view's current row in the editor's selection colour. 1.6 brought a narrow rail on the left of the window, with the files at the top and the settings page
> at the bottom (Ctrl+, too, Esc to go back); a welcome dialog on the first start; and new defaults. 1.5 brought the editor's font, from the monospace faces the machine has, and
> kept the text clear of the scrollbars and the minimap. 1.4 made `Space rj` move the bar between stacked panes down and
> `Space rk` up. 1.3 made Space a leader key, with `Space rh`, `rj`, `rk`, `rl` to move the bar between two panes from
> either of them. 1.2 brought a minimap beside the text; `:set` for every item on the status bar; quicker pane keys
> (`g=`, `g+`, `gt`…) and a resize step of your choice; and dialogs that take the keyboard when they open. 1.1 brought a
> Linux installer. 1.0, the first release, brought tabs, split panes and Vim's keys; files read and written in their own
> encoding, line endings and indentation; syntax highlighting; and a read-only hex viewer. See
> [RELEASENOTES.md](RELEASENOTES.md).

**Tabs and panes.** Each pane holds its documents as tabs. A dot marks unsaved changes, and a tab closes with its **×**,
a middle click or Ctrl+F4. A double-click on the empty part of a pane's tab strip opens a new untitled tab there. A
right-click on a tab opens its menu: close it, the others, those to its right or all, copy its file's path, or split it
off to the right or below. Ctrl+Tab and Ctrl+Shift+Tab, or `gt` and `gT`, move between tabs. Panes split any way you
like: right or down from the **View** menu, `Ctrl+W v` and `Ctrl+W s`, or `:vs` and `:sp`, each opening a new untitled
document in the new pane, or the file you name (`:sp notes.txt`). The View menu and `Ctrl+W` also close a pane, keep
only this one, make them all the same size (`g=` too), and move to the next one. With several panes, the one with the
keyboard has an accent frame, and `Ctrl+W h`, `j`, `k`, `l` (or `gh`, `gj`, `gk`, `gl`) move to the pane on that side.
`Ctrl+W +`, `-`, `>`, `<` (or `g+`, `g-`, `g>`, `g<`) make the active pane taller, shorter, wider or narrower.
Space is the leader key: `Space rl` and `Space rh` move the bar between side-by-side panes right and left, and
`Space rj` and `Space rk` move the bar between stacked panes down and up, from whichever of the two has the keyboard.
`Space mh`, `mj`, `mk` and `ml` move the tab you are on to the pane on the left, below, above or on the right, which
takes the keyboard; so does dragging a tab onto another pane's tabs or the middle of its text (`Escape` cancels the
drag). Drop a tab near an edge of a pane's text instead, that pane's own included, and the pane splits on that side
with the tab in the new half; the half it will take is highlighted while you drag. A pane left without tabs closes.

**Vim.** The editor starts in NORMAL mode, with a broad set of Vim's commands:

- motions and counts;
- operators and text objects (`dw`, `ci(`, `yiw`, `>}`);
- visual and line-visual modes, which the mouse enters too: a drag, a Shift+click or a double-click selects in visual
  mode, and the line numbers select whole lines;
- registers and macros;
- `.` to repeat;
- `/` and `?` searches that highlight every match as you type, and after Enter, until `:noh`;
- `:s` substitution over a range;
- `:set` options (`ignorecase`, `smartcase`, `wrapscan`, `hlsearch`, `incsearch`, `expandtab`, `shiftwidth`,
  `tabstop`); the last three are the file's indentation, as the status bar shows it. The bar's other file items are
  `:set` options too, under Vim's names: `fileformat` (`unix`, `dos`), `fileencoding` (`utf-8`, `latin1`, `cp1252`…)
  with `bomb`, and `filetype` (`python`, `cs`…). `:set lang` (or `:set language`) opens the language list, as the
  bar's language button does.

The registers, the last search and the last `f`/`t` are shared by every pane. Files are driven the Vim way too:
`:w`, `:q`, `:wq`, `:x`, `:e`, `:enew`, `:bn`, `:bp`, `:wa` and `:qa`, with `:q!`, `:enew!` and `:qa!` to throw
changes away, and Vim's abbreviations (`:vsp`, `:clo`). **Help → Key Bindings** (F1, or `:help`) lists every command.
Vim can be switched off in **Settings → Vim Mode**: the keys then type, as in any editor. While it is on, the menus
and the editor's right-click menu show the Vim keys of the commands that have them.

**Files.** Open them with **File → Open…** (several at once), by dropping them on a pane, by naming them on the
command line, or from the explorer. The explorer is a panel on the left of the panes, hidden until you show it with its
button on the status bar, **View → Explorer** or Ctrl+Shift+E; drag its edge to widen it. **Open Folder…**, in
the panel or the **File** menu, shows a folder's files and folders as a tree, folders first; a double-click or Enter
opens a file in the pane you are in, Esc goes back to the text, **Refresh** reads the folder again after changes made
outside the editor, and **Close Folder** empties the panel. Its right-click menu creates a file (which opens) or a
folder, renames one (F2; the tabs of the files it moves follow them) and deletes one (Delete), to the Recycle Bin or
the trash after asking, or for good after asking again where there is none; the tabs of deleted files close, unless
they hold unsaved changes. It also copies a file's or a folder's full path (Shift+Alt+C), or its path from the
explorer's folder (Ctrl+Shift+Alt+C). Dropped near an edge of a pane's text, they split that pane on that side and open in the new half; as for
a tab, the part of the pane they will go to is highlighted while you drag. A name that does not exist yet, in a folder that does, opens an empty document that the first save
creates. A file opened from the system — a double-click, *Open with* — while the editor is running opens as a tab in
the window you used last, which comes to the front; started without a file, the editor opens a new window, so
several can run side by side. The editor reads each file the way it is written, and writes it back the same way:

- **Encoding.** A byte-order mark, else valid UTF-8, else Windows-1252. **Tools → Reopen with Encoding…** reads the
  file again in another encoding; **Change File Encoding…** sets the one it is saved in. On offer: UTF-8 with or
  without BOM, UTF-16 LE/BE, Windows-1252, ISO-8859-1, ISO-8859-15, Windows-1250 and Windows-1251. A save into an
  encoding that cannot hold the text is refused, naming the first such character with its line and column, and the
  file is left untouched.
- **Line endings**, LF or CRLF, as the file has them; **Tools → Line Endings** changes them.
- **Indentation**, tabs or spaces and how many, read from the file, else the default from **Settings**;
  **Tools → Indentation** changes what Tab and `>>` insert.

An open file that another program changes is brought up to date in its tab within about half a second, without asking:
a log grows as it is written. The caret, the selection and the scroll stay where they are, unless nothing is selected
and the caret is on the last line, on screen (`G`, or Ctrl+End): the view then follows the end of the file. An update
clears the tab's undo history. Unsaved changes are never replaced: the status line says that the file changed, and
saving asks before it overwrites it, also when the file changed while the editor was closed. Saving under the name of
another file that is already there (`:w other.txt`) asks too. A deleted file keeps its tab, which follows the file
again if it comes back. A hex tab does not follow changes; the hex view beside a text does.

Closing a document with unsaved changes asks whether to save them. Quitting does not: the tabs, the splits and every
unsaved change, untitled documents included, are kept, and the next start brings them back as they were, files named
on the command line opening beside them. The explorer comes back shown or hidden as you left it, with its folder if
that folder still exists. While the editor runs, all of this is also kept every five seconds when something changed, so
a crash loses no more than the last few seconds of typing. `:qa!` keeps the tabs but throws the changes away. A second
window started while one is open starts empty, and asks about unsaved changes when it closes.

**Syntax highlighting** comes from the TextMate grammars [TextMateSharp](https://github.com/danipen/TextMateSharp)
ships, chosen by the file's extension. **Tools → Set Language…**, or the language on the status bar, picks another
one. Colours follow the theme.

**Markdown preview.** A Markdown or plain-text document, saved or not, is shown as it will read in a panel on the right
of the panes. Open it with the first button of the status bar, **View → Markdown Preview**, a right-click on the text or
Ctrl+Shift+V; the same four hide it again. It follows the tab you are in and what you type: headings, lists and task
lists, tables, quotes, code and front matter, as GitHub reads them. HTML is shown as it is written. The preview is
read-only but for its checkboxes: a click on one, or Space once Tab has reached it, writes or removes the `x` in the text,
as one change to undo. A click on a link opens a web page or an e-mail address with the system, goes to a heading of the
document, or opens a file in a tab; any other link is refused. Images are shown when they are files found from the
document's folder; the preview never fetches one from the network, and shows its description as a link instead. Drag the
panel's edge to resize it. **»** hides it until you show it again, at the same place; **×** closes it, and it then opens where the caret
is. F6 moves the keyboard to the panel and back, and Esc goes back to the text. The panel is closed when the editor starts.

**Hex view of a document.** The same panel shows the bytes of the document you are in, saved or not, in the place of the
preview: never both. Open it with the second button of the status bar, **View → Hex View**, a right-click on the text or
Ctrl+Shift+H. Its header says which bytes they are: *On disk*, those of the file, while nothing is unsaved; *Not saved
yet*, those that saving would write, in the document's encoding and with its line endings. It follows what you type,
and a change of encoding or line endings. It is read-only. Bytes are selected and copied as in the hex viewer below.

**Hex viewer.** A file that looks binary opens with a question: the read-only hex viewer (the default), as text
anyway, or not at all. A file over 32 MB, the largest the editor opens as text, is offered the viewer alone.
**File → Open as Hex…** opens any file there directly, whatever its size, and **Tools → Reopen as Hex** or
**Reopen as Text** switches a tab between the two. Rows are 16 bytes, `hexdump -C` style, read from the file as you
scroll. Press and drag in the hex column, or in the text column, to select bytes there; the same bytes are highlighted
in the other column, and Shift with a click extends the selection. The right-click menu copies them as a hex string
(`48 65 6C 6C 6F`), as text (as the column shows it), or as an address range (`0x00000001 - 0x00000004`); **Ctrl+C**
copies them as the column they were selected in shows them. Hex and text copies stop at 1 MB; the range has no limit.

**The status bar** shows, left to right:

- the buttons of the Markdown preview, the hex view and the explorer, on the files page;
- the Vim mode;
- the line and column;
- the indentation;
- the encoding;
- the language;
- the line endings;
- the font size.

The last five are buttons that change them: the font size lists the sizes to pick from, the current one checked, and
applies to every editor, as the zoom does.

**Settings** apply at once and are remembered: the theme (light, dark or following the system), Vim mode, word wrap,
the minimap beside the text, the hex view and the Markdown preview (press or drag on it to scroll; off, a plain
scrollbar is back), how far the resize keys move a splitter (2, 5 or 10% of the split from the menu, any step from 1
to 50 on the settings page), and the indentation and line endings a new document starts with. The navigation bar on the
left of the window has two icons: the files at the top, the split editor itself, and the settings at the bottom, a page
that shows all of them grouped into Text, Appearance, Shell, Editing and New files, each with its full range; *Text* also
sets the font the editors and the hex view draw a file in, from the monospace faces the machine has. The gear in the
title bar and **Settings → All Settings** (Ctrl+,) open that page too, and Esc goes back to the files. Beside the gear,
one button switches between the light and the dark theme, and another shows the About dialog. *Shell* is the window
around the page: the menu bar below the title bar or in it; the navigation bar on any side, with small or large icons,
with or without titles; the title and the status bar, shown or not; and, on Linux, how round the window's corners are.
**View → Zoom In / Zoom Out / Reset Zoom** (Ctrl+=, Ctrl+-, Ctrl+0) sets the editor's
font size, between 6 and 72, as the settings page's font size does. Ctrl+wheel over the text, the hex view or the Markdown
preview zooms too, one size per notch: up zooms in, down zooms out. So does the touchpad's zoom gesture: spread two fingers to zoom
in, pinch them to zoom out. **Help → About Enigma Text Editor** shows the version
and the commit it was built from.

## Your data

The editor keeps four things of its own, in a per-user application-data folder:

- your preferences, in `settings.json`;
- its log;
- `instance.json`, which names the window you used last, so that a file opened from the system goes to it. That
  window removes the file when it closes.
- `session.json`, what was open when you last quit, kept up to date every few seconds while the editor runs: the
  tabs, the splits and the explorer's folder; the text of each unsaved change is in a file of its own in the
  `unsaved` folder beside it. `session.lock` marks the window that keeps it.

Your documents are the files you open and save — and, until you save them, the unsaved changes the session keeps.

| Platform | Folder                                                                  |
|----------|-------------------------------------------------------------------------|
| Windows  | `%APPDATA%\Enigma.TextEditor`                                           |
| Linux    | `$XDG_CONFIG_HOME/Enigma.TextEditor` (`~/.config` by default)           |
| macOS    | `Enigma.TextEditor` under the folder .NET resolves as `ApplicationData` |

- `settings.json` is readable JSON. A key it lacks keeps its default. A file that cannot be read is moved aside to
  `settings.invalid.json`, the log says so, and the editor starts with the defaults.
- `session.json` is readable JSON too, and each file of `unsaved` is the plain text of one unsaved document. A
  session that cannot be used, or read, is moved aside to `session.invalid.json`, its texts to `unsaved.invalid`, the
  status line and the log say so, and the editor starts without it. One unreadable text is moved there alone, and the
  rest comes back. When nothing can be moved either, the session stays as it is and this one is not kept: closing then
  asks about unsaved changes.
- `logs/app.log` is the log, one file per day, with two weeks kept.
- `logs/early-errors.log` exists only when a failure came before the log was ready — while the settings were read,
  say — and holds each such failure in full.

## Requirements

- .NET SDK 10.0.100 or later to build (pinned in `global.json`, rolls forward to newer feature bands). The Linux
  installer bundles the .NET runtime with the application by default; a framework-dependent build needs the .NET 10
  runtime instead
- Windows 10/11, Linux (X11) or macOS

## Build, run, test

```bash
dotnet build Enigma.TextEditor.slnx
dotnet run --project src/Enigma.TextEditor.Desktop -- [file …]
dotnet test --solution Enigma.TextEditor.slnx
```

To run it on a machine without the SDK, publish it for that platform: `packaging/windows/publish.ps1` (or
`publish.bat`) on Windows, `packaging/linux/publish.sh` on Linux. `docs/RELEASE.md` says where the output lands, and how
to bundle the .NET runtime instead.

## Install on Windows

`packaging\windows\buildmsi.ps1` (or `buildmsi.bat`, from a `cmd` prompt) builds `artifacts\Enigma.TextEditor.X.Y.Z.msi`
in one step:

1. it runs `git clean -dxf`, which deletes **every file git does not track**: build output, `artifacts\`, IDE folders,
   and any new file you have not added yet;
2. it publishes with `publish.ps1`;
3. it packages the result, uncompressed, with Enigma.Msi. A copy of Enigma.Msi's worker is in
   `packaging\windows\Enigma.Msi.Worker\`.

```powershell
.\packaging\windows\buildmsi.ps1
# Under Windows PowerShell's default execution policy, which refuses local scripts:
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
```

The MSI installs **Enigma Text Editor** for all users in `%ProgramFiles%\Enigma Text Editor`, with a shortcut on the
desktop and one in the program menu. It replaces an earlier version installed from an MSI, and uninstalling it leaves
your settings in `%APPDATA%\Enigma.TextEditor` alone. The version is the `<Version>` of the two csprojs. Building it
needs Windows and the WiX CLI (`dotnet tool install --global wix`) as well as the .NET 10 SDK; the installed
application needs the .NET 10 runtime.

## Install on Linux

`packaging/linux/install.sh` builds the application from this repository and installs it for you. It needs no root and
no `sudo`, and writes nothing outside your home directory. **Enigma Text Editor** is then in your application launcher,
and in your file manager's *Open With* for text files:

```bash
./packaging/linux/install.sh
```

| What                                              | Where (`XDG_DATA_HOME` and `XDG_BIN_HOME` are honoured)            |
|---------------------------------------------------|--------------------------------------------------------------------|
| The application                                   | `~/.local/share/enigma-text-editor`                                |
| A launcher command, `enigma-text-editor [file …]` | `~/.local/bin/enigma-text-editor`                                  |
| The desktop entry                                 | `~/.local/share/applications/enigma-text-editor.desktop`           |
| The icon, in eight sizes                          | `~/.local/share/icons/hicolor/<N>x<N>/apps/enigma-text-editor.png` |

By default the .NET runtime is bundled with the application (about 123 MB), so it runs whatever is installed on the
machine. The installer's options:

- `--framework-dependent` builds against an installed .NET 10 runtime instead (about 44 MB);
- `--from DIR` installs a directory you published yourself;
- `--rid` picks another runtime identifier.

Run the installer again to upgrade in place. `./packaging/linux/uninstall.sh` removes those four things and nothing
else. Your settings and the log, in `~/.config/Enigma.TextEditor`, are left as they are.

## Solution layout

| Path                                        | What it is                                                             |
|---------------------------------------------|------------------------------------------------------------------------|
| `src/Enigma.TextEditor.Core`                | Vim engine, text files, hex model, pane layout, settings — no Avalonia |
| `src/Enigma.TextEditor.Desktop`             | The Avalonia app: composition root, services, ViewModels, Views        |
| `tests/Enigma.TextEditor.Core.UnitTests`    | xUnit v3 tests for the core library                                    |
| `tests/Enigma.TextEditor.Desktop.UnitTests` | xUnit v3 tests for the app, including headless Avalonia tests          |
| `packaging/icon`                            | The application icon's SVG sources                                     |
| `packaging/linux`                           | Linux install, uninstall and publish scripts, desktop entry, icons     |
| `packaging/windows`                         | The Windows publish and installer scripts, and Enigma.Msi's worker     |
| `docs/`                                     | Roadmap, plans, completion records and the release runbook             |

## License

MIT — see [LICENSE.md](LICENSE.md).

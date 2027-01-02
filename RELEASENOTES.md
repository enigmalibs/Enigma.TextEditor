# Release notes

## 1.29.0 — 2027-01-02

A small release that fixes the tooltips of the title bar and of the navigation bar. It adds no feature.

### Fixes

- **A tooltip no longer takes your click.** The tooltip of a title bar button, or of an entry of the navigation bar,
  opened over the item and could cover the next one. A click there only closed it, so you had to click again. It now
  opens beside the item:

  | Item                                                   | Its tooltip opens |
  |--------------------------------------------------------|-------------------|
  | Theme, About and Settings, in the title bar            | Under the button  |
  | An entry, with the navigation bar on the left or right | Beside the entry  |
  | An entry, with the navigation bar at the top           | Under the entry   |
  | An entry, with the navigation bar at the bottom        | Above the entry   |

### Upgrading from 1.28

- **Your settings and your session carry over** unchanged, and you can go back to 1.28. 1.29 adds nothing to either.
- **On Windows, an MSI built from 1.29 upgrades the installed version** in place, 1.28.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.29.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **Enigma.Avalonia.Desktop** goes from 1.6.0 to **1.7.0**, which brings the fix.
- Every other package stays at the version 1.28 has.

### Compatibility

- Windows 10/11, Linux (X11) and macOS, and .NET 10, as before.
- **The window that 1.28 brought has still not been run on Windows or macOS,** by this release or by the library it
  comes from. Try it there before you hand out a build.

### Version

- **1.29.0** is a minor release under Semantic Versioning: tooltips open in another place, and nothing else changes.

## 1.28.0 — 2027-01-02

A minor release that gives the window a title bar of its own, and lets you choose what stands around the page. It is
built on the shell window of Enigma.Avalonia.Desktop 1.6.

### Title bar

- **The icon and the title are on the left.** On the right, before the window's own buttons, are three new ones:
  - **Theme** switches between the light and the dark theme. It goes to the opposite of what you see, also when the
    editor follows the system, and your choice is remembered.
  - **About** shows the About dialog.
  - **Settings** opens the settings page, as the gear in the navigation bar and Ctrl+, do.
- **The three are off while a dialog is open.** The window can still be moved, minimized, maximized and closed.

### Shell settings

The settings page has a new section, *Shell*. Each setting applies at once, is remembered, and goes back with *Reset to
defaults*:

- **Menu bar:** below the title bar, as before, or in it. In the title bar, a long title is cut so that every menu fits.
- **Navigation bar:** on the left, as before, on the right, at the top or at the bottom.
- **Navigation bar entries:** small or large icons, with or without titles. Without them, the title is a tooltip.
- **Title:** shown in the title bar or not. The taskbar and the window switcher show it either way.
- **Status bar:** shown or not. Without it, the bar comes back while you type a `:` command or a search.
- **Rounded corners,** on Linux only: a radius from 0, which is square, to 16. It is 6 at first.

### Dialogs

- **The name of a file or a folder** is typed in a field that turns red while the name is refused, with the reason under
  it.

### Upgrading from 1.27

- **Your settings and your session carry over.** You can go back to 1.27, which ignores the new settings.
- **The editor draws the title bar,** on every system. Your desktop's own title bar, with its buttons and its theme, no
  longer shows.
- **On Linux, the window has a shadow** that takes 40 px on every side, as an invisible part of the window. A click in
  it does not reach the window behind, and a tiled window has a gap of that size around it. A maximized window has no
  shadow and no gap.
- **On Windows, an MSI built from 1.28 upgrades the installed version** in place, 1.27.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.28.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **Enigma.Avalonia.Desktop** goes from 1.4.0 to **1.6.0**.
- Every other package stays at the version 1.27 has.

### Compatibility

- Windows 10/11, Linux (X11) and macOS, and .NET 10, as before.
- **The new window has not been run on Windows or macOS,** by this release or by the library it comes from. Try it there
  before you hand out a build.

### Version

- **1.28.0** is a minor release under Semantic Versioning. It adds settings whose defaults keep the menu bar, the
  navigation bar and the status bar where they were.

## 1.27.0 — 2027-01-01

A minor release that adds a panel on the right of the panes. It shows the document you are in, in one of two ways:

- as the Markdown it will read as, with checkboxes you can tick;
- as its bytes, for a saved file and for a new, unsaved document.

### Markdown preview

- **Open it** with the new first button of the status bar, with **View → Markdown Preview**, from the right-click menu of
  the text, or with Ctrl+Shift+V. They are one switch: the button and both menus show whether the preview is there. It
  is offered for Markdown and plain-text documents, saved or not.
- **It follows what you type and the tab you are in,** and opens where the caret is.
- **It reads Markdown as GitHub does:** headings, lists, task lists, tables, quotes, code, strikethrough, bare links and
  front matter. HTML is shown as it is written.
- **Its checkboxes work.** Ticking `- [ ] an item` writes the `x` in the text, and unticking takes it out. Each tick is
  one change to undo, with Ctrl+Z from the panel too. The rest of the preview is read-only.
- **Its links work.** A web page or an e-mail address opens with the system, a heading comes to the top, and a file
  opens in a tab. Any other link is refused, and the status line says so.
- **Images beside the document are shown.** The preview makes no network request: an image on the web shows its
  description, as a link.
- **Very long content is cut, and says so:** a text over 1,048,576 characters has no preview, and a table shows its first
  300 rows.

### Hex view of a document

- **Open it** with the button next to the preview's, with **View → Hex View**, from the right-click menu of the text, or
  with Ctrl+Shift+H.
- **It works without a file.** The panel's header says which bytes you see: *On disk*, those of the file, while nothing
  is unsaved; *Not saved yet*, those that saving would write, in the document's encoding and with its line endings.
- **It follows** what you type, a change of encoding or line endings, and a file that another program changes.
- **It is read-only.** Bytes are selected and copied as in a hex tab.
- **File → Open as Hex…** and **Tools → Reopen as Hex** still open a hex tab, for files that are not text or are over
  32 MB.

### The panel

- **It holds one view at a time.** Opening the hex view replaces the preview, and the other way round.
- **Drag its edge to resize it.** **»** hides it and keeps your place, until its button brings it back. **×**, at the top
  right, closes it.
- **F6** moves the keyboard to the panel and back; **Esc** goes back to the text.
- **It is closed when the editor starts.**

### Minimap

- **The Markdown preview and the hex view have the minimap of the text,** hex tabs included. Press or drag on it to
  scroll. In the hex view, the mark is the current row.
- **In the preview, it goes by the text:** halfway down the strip is halfway through what is written.
- **Settings → Minimap** turns them all off together, and brings the scrollbars back.

### Hex tabs

- **`G` and `gg` keep the keyboard in the rows** after an arrow key. In a long file, the keys did nothing afterwards
  until you clicked a row.
- **Rows wider than the pane can be scrolled sideways.**

### Upgrading from 1.26

- **Your settings and your session carry over** unchanged, and you can go back to 1.26. 1.27 adds nothing to either.
- **The explorer's button is now third** on the status bar, after the two new ones.
- **On Windows, an MSI built from 1.27 upgrades the installed version** in place, 1.26.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.27.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **Markdig 1.5.1** is new. It reads the Markdown, and is under the BSD 2-Clause licence, which asks for its copyright
  notice to go with a build you hand to others.
- Every other package stays at the version 1.26 has.

### Compatibility

- Windows 10/11, Linux (X11) and macOS, and .NET 10, as before.

### Version

- **1.27.0** is a minor release under Semantic Versioning. It adds to the editor, and changes no setting, no default and
  no key that had a use.

## 1.26.0 — 2026-12-31

A minor release that fixes what a review of the whole editor found, and moves every package to its latest version. It
adds no command and no setting:

- unsaved text survives a session file that cannot be read, a window closed too early, and a system shutdown;
- a save never replaces a file you did not know was there, or that changed while the editor was closed, without asking;
- Vim's commands treat an emoji as one character;
- a tab comes back where you left it;
- on Linux, the text is drawn in a monospace font without choosing one.

### Unsaved text is kept

- **A session that cannot be read is no longer overwritten.** Another program can hold the file for a moment, as a
  backup or an antivirus does: the editor now reads it again a few times. If that does not help, it moves the session
  aside, to `session.invalid.json` and `unsaved.invalid`, and the status line says so. Before, the next save of the
  session replaced it, and every unsaved text in it was lost.
- **One unreadable text no longer costs the others.** It is moved aside alone, and the rest of the session comes back.
- **Closing the window while the editor is still starting loses nothing.** The previous session stays as it was, and
  the editor asks about what you typed meanwhile. Files opened from the system during the start wait for the session.
- **A request to end closes the editor properly** on Linux and macOS, and the session is kept: the system sends one as
  it shuts down, `kill` does, and so does Ctrl+C in the terminal. Before, the editor ignored it until it was killed.
- **Reopen with Encoding… no longer drops what you type while the file is read.** The text stays as it is, and a message
  says why.
- **An autosave that ends late no longer hides a newer change** from the next one.

### A save asks before it replaces a file

- **`:w other.txt` asks when `other.txt` is already there:** *This file already exists*. **Overwrite** replaces it, and
  **Cancel** writes nothing. The same question comes for a new file, as `:e new.txt` opens, when another program has
  created it since.
- **Unsaved text brought back after a restart asks too,** when its file changed while the editor was closed.
- **A file with a very long name can be saved.** Names of more than 217 bytes could be opened but not saved.

### Vim and emoji

- **Every command treats an emoji as one character:** `x`, `r`, `s`, `~`, `f`, `t`, `p`, the visual modes, `:s`, the
  searches and `.`. Before, `x` could leave half of one behind, and the file could then not be saved.
- **A search with a count is much faster in a long file.** `50n` reads the text at most twice instead of fifty times.
- **A pattern that takes too long is no longer highlighted.** After *Match timed out*, each redraw could freeze the
  window for another second.
- **A very large count no longer turns around.** `99999%` in a long file goes to its last line, not its first.

### Tabs, fonts and messages

- **A tab comes back where you had scrolled it,** when you return to it and after a restart, with word wrap too. This
  was the known issue of 1.25. A tab left at the end of a log goes on following it.
- **On Linux, the default font is a monospace one.** The editor used to ask for *Cascadia Mono*, and a machine without
  it could answer with a proportional font.
- **The font list in the settings holds only fonts you can use.** Fonts without Latin letters are gone from it, and the
  page opens without waiting for the list.
- **A failure is told in the editor's own words:** the file is not there, access is denied, the disk is full, another
  program has it locked. A path that no file can have gets the same kind of message instead of the error dialog.
- **A file just over 32 MB is said to be 32.1 MB,** not *32 MB*, when it is refused.
- **On macOS, a file can be renamed to another case of its own name,** `a.txt` to `A.txt`.
- **A move to the trash that fails leaves nothing behind** in the trash on Linux.

### Upgrading from 1.25

- **Your settings carry over** unchanged. 1.26 adds no settings key.
- **The session stays in format version 2,** so you can go from 1.25 to 1.26 and back. 1.26 adds optional values to it,
  which 1.25 ignores.
- **The first save of unsaved text that 1.25 kept asks once,** if its file is there: 1.25 did not note whether the file
  changed since.
- **On Windows, an MSI built from 1.26 upgrades the installed version** in place, 1.25.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.26.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

Every package is at its latest version. These moved:

| Package                                                                  | From    | To     |
|--------------------------------------------------------------------------|---------|--------|
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter | 12.1.4  | 12.2.2 |
| Avalonia.Headless, Avalonia.Skia (tests only)                            | 12.1.4  | 12.2.2 |
| Enigma.Avalonia.Desktop                                                  | 1.3.0   | 1.4.0  |
| Enigma.Icons.Avalonia                                                    | 1.0.0   | 1.1.1  |
| Microsoft.Extensions.Hosting                                             | 10.0.16 | 11.0.1 |

Microsoft.Extensions.Hosting 11 also supports .NET 10, so the editor stays on it.

### Compatibility

- Windows 10/11, Linux (X11) and macOS, and .NET 10, as before; now on Avalonia 12.2.2, with AvaloniaEdit 12.0.0.

### Version

- **1.26.0** is a minor release under Semantic Versioning. It fixes defects, and asks before two kinds of save that
  used to replace a file without a word. The settings file and every default setting stay as they were; only the font
  that *Default* stands for on Linux is another one.

## 1.25.0 — 2026-12-24

A minor release about files that other programs change while they are open in the editor. It adds no command and no
setting:

- an open file that another program changes is shown as it now is, without asking: a log grows in its tab;
- the view stays where you are reading, or follows the end of the file when that is where you are;
- unsaved changes are never replaced, and saving over a file that changed meanwhile asks first.

### Open files follow their changes on disk

- **A file that another program changes is brought up to date in its tab,** within about half a second. Before, the
  tab went on showing the file as it was when it was opened.
- **It works for a file that is added to, rewritten or cut short,** and for a file that did not exist yet when you
  opened it by name, once another program creates it. Tabs that are not showing are kept up to date too.
- **The encoding stays the one the tab has,** the one you chose with **Tools → Reopen with Encoding…** included.
- **An update clears the tab's undo history.** Undo cannot go back to the file as it was before the other program
  changed it.
- **With Vim on,** an update ends insert mode. A visual selection stays, unless the change reaches it: the mode is then
  normal again.
- **A tab in the hex viewer is not followed.** It shows the file as it was when it was opened.

### The view keeps its place, or follows the end

- **The caret, the selection and the scroll stay where they are** while the file grows, so you can read, select and
  copy in the middle of a log that is being written.
- **The view follows the end of the file** when nothing is selected, the caret is on the last line and that line is on
  screen. `G` with Vim on, or Ctrl+End, puts you there.
- **Scroll back with the wheel and the view stops following,** so that you can read. Scroll down to the last line and
  it follows again.
- **A tab left on its last line comes back at the new end** when its file grew while you were in another tab.
- **Two panes on the same file each do their own:** one can follow the end while you read in the other.

### Unsaved changes are kept, and a save asks first

- **A document with unsaved changes is never updated from the disk.** The status line says once that the file *changed
  on disk* and that it is not reloaded while it has unsaved changes. Undo back to the saved text, and the document
  takes the file's new text.
- **Saving over a file that another program changed asks first:** *This file has changed on disk*.
  - **Overwrite** replaces what the file holds with your text;
  - **Cancel** writes nothing, and your changes stay unsaved in the tab.
- **The question comes whichever way you save:** Ctrl+S, `:w`, `:wq`, **File → Save All**, or the save offered when you
  close a tab. A file that no other program changed is saved without a question, as before.

### Files that go away or cannot be read

- **A deleted file keeps its tab,** with its text. If the file comes back, as a log that is rotated does, the tab
  follows it again. Saving a file that is gone writes it again, without a question.
- **A file that cannot be read again,** because another program locks it or because it has grown over 32 MB, leaves the
  tab as it was. The status line says why, once, and the editor tries again when the file next changes.

### Upgrading from 1.24

- **Your settings carry over** unchanged. 1.25 adds no settings key.
- **The session stays in format version 2,** as 1.24 writes it, so you can go from 1.24 to 1.25 and back.
- **On Windows, an MSI built from 1.25 upgrades the installed version** in place, 1.24.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.25.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **No package moves.**
- Microsoft.Extensions.Hosting stays at **10.0.16**, the latest 10.0 patch. Its 11.0.1 belongs to .NET 11 and is not
  taken: the editor runs on .NET 10.
- **The Avalonia set is held back at 12.1.4,** with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.6 and 12.2.2 are
  out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.24.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Going back to a text tab shows the top of its file, wherever it was scrolled to, unless the tab was left on its last
  line and its file has grown since. The caret is kept, and the next motion brings the view back to it. Until then, a
  tab that was following the end of its file does not scroll with it. This is not new in 1.25, and the fix is not in
  this release.

### Version

- **1.25.0** is a minor release under Semantic Versioning. It:
  - keeps open files up to date with what other programs write;
  - asks before a save replaces such a change.

  The settings file, the session file and every default setting stay as they were.

## 1.24.0 — 2026-12-11

A minor release with two additions and two fixes. It adds no setting:

- the explorer copies the path of a file or a folder, in full or from the explorer's folder;
- a right-click on a tab opens a menu to close tabs, copy the tab's path or split the tab off;
- with Vim on, a selection made with the mouse is a visual selection, so the next key acts on it;
- syntax colours no longer go missing after a file is opened or after a scroll.

### Copying a path from the explorer

- **The explorer's right-click menu has two new items, after Delete:**
  - **Copy Path** (Shift+Alt+C) puts the full path of the file or folder on the clipboard;
  - **Copy Relative Path** (Ctrl+Shift+Alt+C) puts its path from the explorer's folder, with the platform's
    separators: `src\App.cs` on Windows, `src/App.cs` on Linux and macOS.
- **The two keys work in the tree** on the selected file or folder, as F2 and Delete do.
- **A right-click on the tree's empty part selects nothing.** Copy Path then copies the explorer's folder itself, and
  Copy Relative Path is disabled.
- **The rows that only say something**, *Reading…* or *No access*, offer neither copy.
- **The status line confirms** with *Copied* and the path. If the clipboard refuses the copy, as when another program
  holds it, the status line says *The path could not be copied* and why, and nothing else happens.
- **Help → Key Bindings** lists both keys under *Files & tabs*.

### A menu on the tabs

- **A right-click on a tab opens a menu about that tab.** It does not switch to the tab. The menu has:
  - **Close** (Ctrl+F4, or `:q` with Vim on);
  - **Close Others**, disabled when the tab is the pane's only one;
  - **Close to the Right**, disabled on the last tab;
  - **Close All**;
  - **Copy Path**, which copies the full path of the tab's file, as the explorer's Copy Path does. It is disabled for
    an untitled document;
  - **Split Right** and **Split Down**, which move the tab into a new pane on that side, as dropping it near that
    edge does. They are disabled when the tab is the pane's only one.
- **Closing several tabs closes them one by one.** Each tab with unsaved changes asks about them, as Ctrl+F4 does.
  **Cancel** stops there, and the tabs not yet closed stay open.
- **Close All on a pane of a split closes the pane too,** as closing its last tab does. On the only pane, it leaves
  the pane empty.
- **After an item, the keyboard goes back to the text.** After a split, it is in the new pane.
- **A right-click on the empty part of a tab strip opens no menu.** A double-click there still opens a new tab.
- **Help → Key Bindings** lists *Right-click a tab* under *Files & tabs*.

### Mouse selections are visual selections with Vim on

- **A drag on the text, or a Shift+click, now selects in visual mode,** and the status bar shows `VISUAL`:
  - before, the text was selected but the mode stayed NORMAL, so the next key acted on the caret. `d` waited for a
    motion instead of deleting the selection;
  - the mode changes when the button is released;
  - a double-click already selected a word in visual mode, and still does.
- **In a visual mode, a drag or a Shift+click replaces the visual selection** with the one the mouse made. Before,
  the editor showed the new selection, but the next key acted on the old one.
- **A click or a drag on the line numbers selects whole lines in linewise visual mode,** and the status bar shows
  `V-LINE`, as after `V`.
- **A press inside a selection starts a new selection,** as anywhere else. Before, pressing inside the selection and
  dragging picked the text up and moved it, without Vim knowing. Text and files dropped from elsewhere still land in
  the editor.
- **A menu's Cut, Copy, Paste or Delete ends a visual mode.** This covers the right-click menu's four items and the
  Edit menu's Cut, Copy and Paste. Vim's `d`, `y` and `p` do the same:
  - the caret goes where a click would put it;
  - `gv` selects the same text again.

  Before, the mode stayed VISUAL after the edit: after a Cut, on text that was no longer there.
- **Unchanged:**
  - a plain click places the caret and ends a visual mode;
  - in insert mode, the mouse selects as before, and the mode stays insert;
  - Alt with a drag still makes a block selection. Vim's block mode is not in the editor, so the mode stays as it
    was;
  - with Vim off, the mouse works as before, and dragging a selection still moves the text.
- **Help → Key Bindings** lists *Drag, Shift+click* under *Visual mode*.

### Syntax colours stay on

- **A file now opens in its colours.** Before, a file could open with no colour at all, a Markdown file often:
  - only the text typed in it afterwards was coloured;
  - moving its tab to another pane was the only way to colour the rest;
  - it could happen however the file was opened: the Open dialog, a drop, a double-click in the system or the
    explorer.
- **Lines no longer lose their colours after a scroll.** This was the *Known issue* of releases 1.10 to 1.23. A line
  drawn before its colours were ready is now coloured as soon as they are, wherever you scrolled in between.
- **A file can show plain for a moment after it opens,** the first time its pane shows that language, while the
  editor prepares the language's colours in the background. The window keeps responding meanwhile.

### Upgrading from 1.23

- **Your settings carry over** unchanged. 1.24 adds no settings key.
- **The session stays in format version 2,** as 1.23 writes it, so you can go from 1.23 to 1.24 and back.
- **On Windows, an MSI built from 1.24 upgrades the installed version** in place, 1.23.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.24.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **No package moves.**
- Microsoft.Extensions.Hosting stays at **10.0.16**, the latest 10.0 patch. Its 11.0.1 belongs to .NET 11 and is not
  taken: the editor runs on .NET 10.
- **The Avalonia set is held back at 12.1.4,** with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.6 and 12.2.1 are
  out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.23.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Version

- **1.24.0** is a minor release under Semantic Versioning. It:
  - adds path copies to the explorer, and a menu to the tabs;
  - makes mouse selections visual selections with Vim on;
  - fixes the syntax colours.

  The settings file, the session file and every default setting stay as they were.

## 1.23.0 — 2026-12-10

A minor release for files that other programs have open. It adds no command and no setting:

- a file another program has open now opens, even while that program writes it: a log being written, a CSV open in a
  spreadsheet, a file a build tool holds;
- a file another program locks outright, which no other program can read, is reported as locked, with what to do.

### Files other programs have open now open

- **Before, such a file did not open.** The editor showed *This file could not be opened* and *The process cannot
  access the file '…' because it is being used by another process*. Its hex view could open it, but the text could
  not.
- **Now it opens as any other file:**
  - from the Open dialog, a drop, the command line, `:e`, `:sp`, `:vs` and the explorer;
  - with the session at the start;
  - with **Tools → Reopen with Encoding**.
- **The text is what the file holds when it is opened.** Lines another program adds later are not shown.
- **The tab is not read-only,** and you can edit it. Saving it while the other program still holds the file can fail,
  as it did before. The file is then left as it was, and **File → Save As** saves your text elsewhere.
- **A file another program locks outright still cannot be read.** Some programs let no other program read a file
  while they hold it, and only an administrator's tools can get past that. On Windows, the message now says so:
  *another program has it locked and lets no other program read it. Close it there, then try again.* Every other
  reason a file cannot be opened shows the message it showed before.

### Upgrading from 1.22

- **Your settings carry over** unchanged. 1.23 adds no settings key.
- **The session stays in format version 2,** as 1.22 writes it, so you can go from 1.22 to 1.23 and back.
- **On Windows, an MSI built from 1.23 upgrades the installed version** in place, 1.22.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.23.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- Microsoft.Extensions.Hosting **10.0.15 → 10.0.16**, the latest 10.0 patch. Its 11.0.1 belongs to .NET 11 and is
  not taken: the editor runs on .NET 10.
- **The Avalonia set is held back at 12.1.4,** with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.6 and 12.2.1 are
  out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.22.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.23.0** is a minor release under Semantic Versioning. It opens files that other programs have open, and explains
  the files it cannot read because another program locks them. The settings file, the session file and every default
  setting stay as they were.

## 1.22.0 — 2026-12-07

A minor release for select all with Vim on. It adds no setting:

- `Ctrl+A` in normal mode selects the whole file in linewise visual mode, as `ggVG` does, so `Ctrl+A` then `c`
  replaces everything;
- the Edit menu's **Select All** and the editor's right-click **Select All** do the same.

### Ctrl+A selects the whole file in visual line mode

- **With Vim on, `Ctrl+A` in normal mode selects every line in linewise visual mode,** and the status bar shows
  `V-LINE`. Before, it selected the text but stayed in NORMAL, so the next key could not act on the selection: `c`
  waited for a motion.
- **The next key acts on all of it,** as after `ggVG`:
  - `c` empties the file and starts insert mode, to type its new contents;
  - `d` deletes every line;
  - `y` copies every line, and `p` puts them back as lines;
  - `>`, `<`, `~`, `u`, `U`, `J` and the rest of the visual commands act on every line;
  - `Esc` stops selecting, and `gv` selects the whole file again.
- **In a visual mode, `Ctrl+A` selects the whole file instead.** A command half typed before it, such as a `d`
  waiting for its motion, is dropped.
- **The menus do the same.** **Edit → Select All** and the right-click **Select All** show `Ctrl+A` and the Vim keys
  `ggVG`, and they now do what those keys do.
- **Unchanged:**
  - in insert mode, `Ctrl+A` and the menus select everything as before, and typing replaces it;
  - with Vim off, as before;
  - while the `:` or `/` line is open, as before.
- **A recorded macro takes `Ctrl+A` down** and plays it back.
- Vim's own `Ctrl+A`, which adds to the number under the caret, was never in the editor and is not added.
- **Help → Key Bindings** lists `Ctrl+A` under *Visual mode*.

### Upgrading from 1.21

- **Your settings carry over** unchanged. 1.22 adds no settings key.
- **The session stays in format version 2,** as 1.21 writes it, so you can go from 1.21 to 1.22 and back.
- **On Windows, an MSI built from 1.22 upgrades the installed version** in place, 1.21.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.22.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- xunit.v3 **4.0.3 → 4.0.4**, for the tests only.
- **The Avalonia set is held back at 12.1.4,** with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.6 and 12.2.1 are
  out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Microsoft.Extensions.Hosting stays at **10.0.15**, the latest 10.0 patch. Its 11.0.0 belongs to .NET 11 and is not
  taken: the editor runs on .NET 10.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.21.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.22.0** is a minor release under Semantic Versioning. It makes `Ctrl+A` and the Select All menus Vim's select
  all, in linewise visual mode. The settings file, the session file and every default setting stay as they were.

## 1.21.0 — 2026-11-25

A minor release from the code review of 2026-11-19. It adds no command and no setting:

- saving can no longer leave a file empty or cut short, whatever happens part-way through;
- the window keeps responding while files are read and written on a slow disk or a network path;
- the session writes the text of an unsaved change only when it changed, in a file of its own.

### Saving cannot leave a file cut short

- **A save writes the new contents beside the file first,** as `.<name>.<random>.tmp`, flushes them to the disk,
  and only then puts them in the file's place, in one step. A full disk, a network share that drops or a crash
  part-way through leaves the file as it was. Before, it could be left empty or cut short.
- **The file stays what it was:** a symbolic link stays a link, and the file it points to is the one saved. On
  Windows the file keeps its creation time and its attributes, and on Linux and macOS its permissions.
- **A file that cannot be saved is refused as before,** read-only, not yours to write or locked by another program,
  and before anything is written.
- **Where the new contents cannot go beside the file,** in a folder that refuses new files, or for a file another
  program lets you write but not replace, the save writes in place, as before.

### The window keeps responding during file work

On a large file, or a slow or disconnected network path, the window used to stop responding while it waited for the
disk. This work now runs in the background, and the window keeps responding:

- reading the session at the start;
- a save: turning the text into bytes in the document's encoding, and writing them;
- opening a hex view, by hand or with the session;
- checking the files dropped on a pane, named on the command line or handed over by another launch;
- copying bytes from the hex view: reading them and formatting them.

A key typed while a save is writing still leaves the document marked as changed.

### The session writes only what changed

- **Each unsaved change is now a file of its own,** plain text in an `unsaved` folder beside `session.json`.
  `session.json` keeps the tabs, the splits and the explorer, and names those files.
- **The check every five seconds writes only what changed.** After a caret move or a tab switch, only the small
  `session.json` is written. After typing, only the text of the document you typed in is. A large unsaved document
  is no longer written again every few seconds.
- **A text file that has gone costs only that change.** Its tab comes back without it, the rest of the session comes
  back, and the log names what is missing.
- **A session that cannot be used is moved aside with its texts,** to `session.invalid.json` and `unsaved.invalid`,
  and the editor starts without it, as before.

### Fixes and diagnostics

- **A program that sends a window's pipe more than the window reads is refused at once.** It used to hold the pipe
  until its five-second time-out, and a file opened from the system meanwhile waited its turn.
- **A failed create, rename, delete or move to the trash in the explorer is logged** in `app.log`, with the path and
  the error, as well as shown in a dialog. Before, only the dialog said so.
- **A failure before the log is ready,** while the settings are read or the editor is set up, is written in full to
  `logs/early-errors.log`, beside `app.log`. Before, it was lost. The file starts again once it passes 1 MB.

### Under the hood

The review's other findings change how the editor is built, not what it does:

- each radio group of the menus — the theme, the pane resize step, the indentation and the line endings — is one
  list of choices;
- the ex and window commands, the editor's start and close, the session's capture and restore, and the opening of
  files from outside the panes are each a service of their own;
- a pane's tab dragging, file dropping and context menu are each a helper of their own;
- the Vim engine's command line, ex commands, search motions, visual selection, macros and `.` repeat are each a
  class of their own, and the key tables are apart from the key parser;
- the user-interface tests wait for what they check, not for a fixed number of rounds, so a busy machine no longer
  fails them.

### Upgrading from 1.20

- **Your settings carry over** unchanged. 1.21 adds no settings key.
- **The session moves to format version 2,** with the unsaved texts in the `unsaved` folder. The first start of 1.21
  brings back a 1.20 session, unsaved changes included, and writes it again in the new format.
- **Going back to 1.20 does not bring back a 1.21 session.** 1.20 reads only format version 1: it moves
  `session.json` aside to `session.invalid.json` and starts without it. The unsaved texts stay in `unsaved` as plain
  text files until 1.21 next writes its session. Save your changes before going back.
- **`logs/early-errors.log`** appears only after a failure that came before the log was ready.
- **On Windows, an MSI built from 1.21 upgrades the installed version** in place, 1.20.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.21.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **The Avalonia set is held back at 12.1.4,** with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.6 and 12.2.0 are
  out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Microsoft.Extensions.Hosting stays at **10.0.15**, the latest 10.0 patch. Its 11.0.0 belongs to .NET 11 and is not
  taken: the editor runs on .NET 10.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.20.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.21.0** is a minor release under Semantic Versioning. It:
  - makes saving atomic;
  - moves file work off the UI thread;
  - keeps each unsaved change in a file of its own.

  The settings file and every default setting stay as they were. The session file moves to format version 2: 1.21
  reads both versions, and 1.20 sets a version 2 file aside.

## 1.20.0 — 2026-11-17

A minor release about the session:

- the explorer comes back with it, shown or hidden as you left it, with its folder;
- it is kept every five seconds while the editor runs, so a crash loses no more than the last few seconds of typing.

### The explorer comes back with the session

- **Quitting keeps the explorer:** its folder, and whether it was shown. The next start brings it back as you left
  it, shown or hidden, with its folder listed.
- **It comes back last,** after the tabs and the files named on the command line, so listing a large folder does not
  keep your documents waiting.
- **The keyboard stays in the pane you were in,** even when the explorer comes back shown.
- **A folder that no longer exists is not reopened.** The explorer starts with no folder, the tabs still come back,
  and nothing asks you about it. The log notes it.
- **A folder you open before the start has finished** is the one that stays.
- The explorer's width, its expanded folders and its selection are not kept.

### The session is kept while the editor runs

- **Every five seconds, if something changed,** the session is written again: the tabs, the splits, the explorer and
  the text of every unsaved change, untitled documents included. A crash, a kill or a power cut loses no more than
  the last few seconds, and the next start brings the session back as it brings back one you quit.
- **Quitting works as before** and has the last word: nothing written in the background replaces what quitting
  keeps.
- **After `:qa!`**, the tabs and splits are kept but the changes are not, as when quitting.
- **A second window** started while one is open still keeps nothing.
- **The write runs in the background,** one at a time, so writing the file does not hold up typing. A write that
  fails is tried again five seconds later. The log records the first failure and the next success.
- The interval is fixed at five seconds. It is not a setting.

### Upgrading from 1.19

- **Your settings carry over** unchanged. 1.20 adds no settings key and no file.
- **`session.json` gains the explorer's folder** and whether it was shown. The first start of 1.20 finds a 1.19
  session without them, and starts with no folder open and the explorer hidden, as before.
- **Going back to 1.19 reads the same settings and the same session.** 1.19 ignores the explorer's folder.
- **`session.json` is now written while the editor runs,** every few seconds when something changed, not only when
  it closes.
- **On Windows, an MSI built from 1.20 upgrades the installed version** in place, 1.19.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.20.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- Microsoft.Extensions.Hosting **10.0.14 → 10.0.15**. Its 11.0.0 belongs to .NET 11 and is not taken: the editor
  runs on .NET 10.
- **The Avalonia set is held back at 12.1.4**, with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.6 is out, but the
  set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.19.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.20.0** is a minor release under Semantic Versioning. It adds:
  - the explorer in the session;
  - keeping the session while the editor runs.

  The settings file and every default setting stay as they were. The session file stays at format version 1: its
  two new members are optional, and both 1.19 and 1.20 read what the other writes.

## 1.19.0 — 2026-11-10

A minor release with three additions:

- the hex view selects bytes and copies them as a hex string, as text or as an address range;
- Ctrl+wheel and the touchpad's zoom gesture change the font size;
- `:set lang` opens the language list.

### Selecting and copying bytes in the hex view

- **Press and drag in the hex column, or in the text column, to select bytes there:**
  - the selection stays in the column you started in;
  - the same bytes show in the other column, more faintly;
  - Shift with a press extends the selection from where it started;
  - dragging above or below the rows scrolls one row per move and extends the selection;
  - a press past the last byte of a short last row selects that row's last byte;
  - the arrow keys still move the current row and leave the selection as it is.
- **The right-click menu copies the selected bytes:**
  - **Copy Hex String**, as `48 65 6C 6C 6F`;
  - **Copy Text**, as the text column shows them;
  - **Copy Address Range**, as `0x00000001 - 0x00000004`, as wide as the rows write offsets.

  A right-click inside the selection keeps it. Anywhere else on a row, it selects the byte under the pointer. When
  nothing is selected, the items are disabled.
- **Ctrl+C copies the selection** in the format of the column it was made in, with vim on or off. If a `:` command
  or `Ctrl+W` is half typed, it takes the key first.
- **Hex and text copies stop at 1 MB:**
  - a larger selection is not copied, and the status line says *The selection is too large to copy as hex: the limit
    is 1 MB*;
  - the address range is always copied;
  - if the file cannot be read for a copy, the status line says why (*Could not read the selection: …*).
- **The current row is now marked in the editor's current-line colour.** Since 1.7 it used the selection colour,
  which would now look like a selection. Rows no longer light up under the pointer.
- **Each pane has its own selection,** even when two panes show the same file. Switching tabs keeps it, but the
  session does not: after a restart, nothing is selected.

### `:set lang` opens the language list

- **`:set lang` (or `:set language`) opens the language list** for the file it was typed in. It is the same list as
  the one the status bar's language button and **Tools → Set Language…** open. Picking a language sets it for the
  file. Closing the list without a pick changes nothing.
- **`:set lang?` shows the language** (`language=python`), and **`:set lang=<name>` sets it**, as `:set ft?` and
  `:set ft=<name>` do.
- **In the hex view, the command is refused,** as the other file options are: *Not available in the hex view: lang*.
- **Help → Key Bindings** lists `:set language, lang` ("Pick the language from the list") under *Options*.

### Zooming with Ctrl+wheel and the touchpad

- **Ctrl+wheel zooms the text.** It works like **View → Zoom In** and **Zoom Out**:
  - up zooms in and down zooms out, one font size per notch, between 6 and 72;
  - it works over the text, the hex view, the tab strips and the minimap, in every pane;
  - the new size is remembered.
- **A Ctrl+wheel no longer scrolls.** A wheel without Ctrl scrolls as before.
- **Precision touchpads and high-resolution wheels** turn in fractions of a notch. They zoom one size each time the
  fractions add up to a notch.
- **The touchpad's zoom gesture zooms too:** spread two fingers to zoom in, or pinch them to zoom out. On Windows,
  the touchpad sends the gesture as Ctrl+wheel.
- **Help → Key Bindings** lists both under *Application*:
  - `Ctrl+wheel`: "Zoom in (up) or out (down), over the text";
  - *Pinch on the touchpad*: "Zoom in (fingers apart) or out (together), over the text".

### Upgrading from 1.18

- **Your settings carry over** unchanged. 1.19 adds no settings key and no file. Going back to 1.18 reads the same
  settings and the same session.
- **Ctrl+wheel zooms instead of scrolling.** Use the wheel without Ctrl to scroll.
- **A press in the hex view also selects the byte under it,** besides making its row the current one. The current
  row is drawn in the current-line colour.
- **On Windows, an MSI built from 1.19 upgrades the installed version** in place, 1.18.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.19.0.msi`.
- **On Linux,** run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **No change.** The Avalonia set is held back at **12.1.4**, with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.6 is
  out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.18.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.19.0** is a minor release under Semantic Versioning. It adds:
  - selecting and copying bytes in the hex view;
  - `:set lang`;
  - zooming with Ctrl+wheel and the touchpad.

  The settings file, the session file and every default setting stay as they were.

## 1.18.0 — 2026-11-09

A minor release that brings the previous session back. Quitting keeps the tabs, the splits and every unsaved change,
untitled documents included, and the next start brings them back as they were. With vim on, `Ctrl+Y` now redoes in
every mode, as the Edit menu says.

### The session comes back

- **Quitting keeps what was open:**
  - the tabs of each pane, in their order, with the one showing;
  - the splits and their sizes, and the pane you were in;
  - each tab's caret and scroll position. A hex view comes back as a hex view, on its row.

  The next start brings them all back. It holds however the window closes: the close button, Alt+F4 or
  **File → Exit**, `:qa`, or the system logging off.
- **Unsaved changes are kept too, and quitting no longer asks about them.**
  - A modified file comes back with its changes, marked unsaved, in the encoding, line endings and indentation it
    will be saved in. That holds even if the file was deleted in the meantime: a save writes it again.
  - An untitled document with text comes back with it, under its name.
  - The dot stays until you save or reload, since undo cannot reach back past the restart.
  - Closing a tab with unsaved changes still asks whether to save them.
  - `:qa!` throws the changes away: the files' tabs come back as the files are on disk, and an untitled document with
    text does not come back.
- **A file with no unsaved change is read again from disk,** in the encoding it was open in, with its indentation and
  the language you chose for it. Edits made outside the editor while it was closed therefore show. A file with kept
  changes comes back with the kept text, even if the file changed on disk since.
- **A file that cannot be read back is skipped,** with no dialog:
  - the status line names it once (*Not restored from the previous session: …*), and the log says why;
  - a pane left without tabs closes;
  - with nothing to bring back, the editor starts with a new untitled tab, as before.
- **Files named on the command line open after the session,** in the pane you were in.
- **One window keeps the session: the first one started.** A second window started while it runs starts empty, and
  asks about unsaved changes when it closes, as before. If the session cannot be written, quitting asks as before
  too.
- **The session is written when the window closes.** After a crash, the next start brings back what was open the last
  time the editor closed, not the changes made since.
- **`session.json` sits beside `settings.json`.** It is readable JSON and holds the text of every unsaved change.
  `session.lock` marks the window that keeps it. A file that cannot be used is moved aside to `session.invalid.json`,
  the log says so, and the editor starts without it.
- **Help → Key Bindings** describes the new `:qa` ("Quit; tabs and unsaved changes come back at the next start") and
  `:qa!` ("Quit, throwing every change away; the tabs come back").

### `Ctrl+Y` redoes with vim on

- **`Ctrl+Y` redoes in every mode,** as **Edit → Redo** and the editor's right-click Redo show it, and as
  `Ctrl+Shift+Z` does:
  - in normal mode, it is `Ctrl+R`;
  - in a visual mode, it leaves the selection, then redoes;
  - in insert mode, it redoes without leaving insert mode, as in 1.17.

  In 1.17 it scrolled the view up a line in normal and visual mode, and redid nothing.
- **A recording takes `Ctrl+Y` as the redo** and replays it as one.
- **Vim's scroll of one line up is given up.** `Ctrl+E` still scrolls a line down, and `Ctrl+U` and `PgUp` scroll
  up.
- **Help → Key Bindings** lists `Ctrl+E` alone under *Scrolling*, and `Ctrl+Z, Ctrl+Y` ("Undo, redo, as the Edit menu
  does") under *Editing*.
- **With vim off, nothing changes:** `Ctrl+Y` redid already.

### Upgrading from 1.17

- **Your settings carry over** unchanged. 1.18 adds no settings key.
- **Quitting no longer asks about unsaved changes:** they are kept for the next start. Save them, or use `:qa!`, to
  leave nothing behind.
- **`Ctrl+Y` no longer scrolls a line up** in normal and visual mode: it redoes.
- **Two files are new** in the application-data folder, `session.json` and `session.lock`. The first start of 1.18
  finds no session and starts as before.
- **Going back to 1.17 reads the same settings,** but 1.17 ignores `session.json`: save the changes it keeps before
  going back, or they will not come back.
- **On Windows, an MSI built from 1.18 upgrades the installed version** in place, 1.17.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.18.0.msi`. Uninstalling it leaves the session in
  `%APPDATA%\Enigma.TextEditor`, as it leaves the settings.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **xunit.v3 4.0.2 → 4.0.3**, in the test projects only.
- **The Avalonia set is held back at 12.1.4**, with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.6 is out, but the
  set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.17.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.18.0** is a minor release under Semantic Versioning. It brings the previous session back at the start, keeps
  unsaved changes when the editor quits, and gives `Ctrl+Y` the redo in every mode. The settings file and every
  default setting stay as they were.

## 1.17.0 — 2026-11-06

A minor release that makes find and replace and the mouse work with vim on. `Ctrl+F` and `Ctrl+H` open the find and
replace panel in every mode, and you can type in it in every mode. A click past the end of a line puts the block on
the line's last character, and a double-click selects a word in visual mode.

### Find and replace with vim on

- **`Ctrl+F` and `Ctrl+H` open the panel in every mode,** not only in insert mode. In 1.16, `Ctrl+F` paged down in
  normal and visual mode, and `Ctrl+H` opened a panel you could not type in. `PgDn` still pages down.
  - Opening the panel drops a half-typed command, cancels an open `:` or `/` line and leaves a visual mode. Insert
    mode stays as it is.
  - From visual mode, the panel takes the selected word as what to find.
- **The panel's fields take the keyboard in every mode.** Typing, `Backspace`, the arrows, `Ctrl+Z` and `Enter` (the
  next match) work as they do with vim off, and `Esc` closes the panel. In 1.16, typing did nothing outside insert
  mode, and `Esc` went to vim, so the panel stayed open.
- **`Esc` in the text closes the panel** in normal mode when nothing is half typed. In insert mode, in a visual mode
  or with a command half typed, the first `Esc` is vim's and a second one closes the panel.
- **In find and replace, `Tab` in the find field goes to the replace field,** and `Shift+Tab` comes back, with vim on
  or off. It used to stop on the panel's toggles and buttons first. The find-only panel keeps the usual order.
- **Help → Key Bindings** lists `Ctrl+F, Ctrl+H` under *Search & replace*, and `PgDn, Ctrl+B, PgUp` under
  *Scrolling*.

### The mouse with vim on

- **A click past the end of a line puts the block on the line's last character** in normal mode, so `x` deletes the
  character under the block. In 1.16 the block sat after the line, and `x` deleted the character to its left.
  - A click also ends a visual mode.
  - `j` and `k` after a click start from the column you clicked.
- **A double-click on a word selects it in visual mode.** The status bar shows VISUAL, `d`, `y`, `c` and the other
  operators act on the word, and `Esc` or a click ends it. In 1.16 the word was selected but the editor stayed in
  normal mode, so `d` started a delete instead of deleting the word.
  - A drag after the double-click extends the selection a word at a time.
  - A triple-click selects the line, in V-LINE mode.
- **Help → Key Bindings** lists the double-click under *Visual mode*.
- **In insert mode, and with vim off, the mouse works as before.**

### Upgrading from 1.16

- **Your settings carry over** unchanged. 1.17 adds no settings key and no file, and going back to 1.16 reads the same
  file.
- **`Ctrl+F` no longer pages down** in normal and visual mode: use `PgDn`.
- **On Windows, an MSI built from 1.17 upgrades the installed version** in place, 1.16.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.17.0.msi`.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **No change.** The Avalonia set is held back at **12.1.4**, with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.5
  is out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.16.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.17.0** is a minor release under Semantic Versioning. It makes the find and replace panel and the mouse work
  with vim on, gives `Ctrl+F` to the find panel, and keeps every stored format and every default setting.

## 1.16.0 — 2026-11-04

A minor release that fixes undo with vim on. `Ctrl+Z` in insert mode no longer opens the *Something went wrong*
dialog: it takes back what you typed and leaves you in insert mode. Every other way to undo or redo now works the same
way, from the keys, the menus and *Reopen with encoding*.

### Undo and redo with vim on

- **`Ctrl+Z` in insert mode undoes, and you stay in insert mode.** In 1.15 it showed an error, and the next `Esc`
  showed a second one and left the editor in insert mode.
  - The first `Ctrl+Z` takes back what you typed since you entered insert mode. Another one goes further back.
  - What you type after it is a step of its own: `Esc` then `u` takes back only that.
  - `.` repeats only what you typed after the undo, and a recording replays the undo as you made it.
- **`Ctrl+Y` and `Ctrl+Shift+Z` in insert mode redo**, the same way, without leaving insert mode.
- **In normal mode, `Ctrl+Z` is `u` and `Ctrl+Shift+Z` is `Ctrl+R`**, so the caret lands where `u` puts it.
  `Ctrl+Y` still scrolls the view up a line.
- **In a visual mode, `Ctrl+Z` and `Ctrl+Shift+Z` leave the selection**, then undo or redo.
- **Edit → Undo and Redo, and the editor's right-click Undo and Redo,** take the same path, and no longer fail in
  insert mode.
- **Reopen with encoding in insert mode** no longer fails: the editor goes back to normal mode before the file is read
  again.
- **Help → Key Bindings** lists `Ctrl+Z, Ctrl+Y` under *Inserting*.
- **With vim off, nothing changes.**

### Upgrading from 1.15

- **Your settings carry over** unchanged. 1.16 adds no settings key and no file, and going back to 1.15 reads the same
  file.
- **On Windows, an MSI built from 1.16 upgrades the installed version** in place, 1.15.0 included.
  `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.16.0.msi`.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **No change.** The Avalonia set is held back at **12.1.4**, with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.5
  is out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.15.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.16.0** is a minor release under Semantic Versioning. It fixes undo and redo with vim on, gives `Ctrl+Z` and
  `Ctrl+Shift+Z` vim's undo and redo, and keeps every stored format and every default.

## 1.15.0 — 2026-11-03

A minor release that makes the icon bigger. Its editor window, still without a tile, is drawn larger so it fills its
frame, and it reads better on the taskbar and in a launcher. Nothing else changes.

### Application icon

- **The editor window fills its frame.** It is the same drawing as 1.14's, on the same transparent background and in
  the same blues:
  - the gutter of line marks;
  - the four lines of text with the green block cursor;
  - the status bar with its green mode pill.

  It is drawn about a quarter larger, and its longest side now runs almost from edge to edge.
- **The small sizes are redrawn too.** From 16 to 32 pixels, the simplified drawing with heavier shapes fills the same
  area.
- **It shows everywhere the icon showed:**
  - the Windows executable and taskbar;
  - the window, on every platform;
  - the About dialog;
  - the MSI's shortcuts and its *Installed apps* entry;
  - the Linux launcher.
- **The sizes are unchanged:** ten in the Windows icon, from 16 to 256 pixels, and eight in the Linux icon theme.

### Upgrading from 1.14

- **Your settings carry over** unchanged. 1.15 adds no settings key and no file, and going back to 1.14 reads the same
  file.
- **On Windows, an MSI built from 1.15 upgrades the installed version** in place, 1.14.0 included:
  - `packaging\windows\buildmsi.ps1` names it `Enigma.TextEditor.1.15.0.msi`;
  - the script takes the version from the projects, so it needs no change of its own.

  Explorer may show the old icon on a shortcut until its icon cache refreshes.
- **On Linux, run `packaging/linux/install.sh` again** to pick up the new icon. Some desktops cache icons until you log
  in again.

### Dependencies

- **No change.** The Avalonia set is held back at **12.1.4**, with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.5
  is out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.

### Compatibility

- Unchanged from 1.14.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.15.0** is a minor release under Semantic Versioning. It changes the icon, and keeps every stored format and every
  default.

## 1.14.0 — 2026-11-03

A minor release with a new look for the icon and a Windows installer. The icon keeps its editor window but loses the
dark tile behind it. On Windows, one script now builds an MSI that installs the editor for all users, with its
shortcuts, and replaces a version installed from an earlier MSI.

### Application icon

- **The dark rounded tile is gone.** The editor window (the gutter of line marks, the four lines of text with the green
  block cursor, and the status bar with its green mode pill) now stands on a transparent background, in the same blues.
- **It shows everywhere the icon showed:** the Windows executable and taskbar, the window on every platform, the About
  dialog, and the Linux launcher.
- **The sizes are unchanged:** ten in the Windows icon, from 16 to 256 pixels, and eight in the Linux icon theme. The
  small sizes (16 to 32 pixels) still come from a simplified drawing with heavier shapes.

### Windows installer

- **`packaging\windows\buildmsi.ps1`**, or `buildmsi.bat` from a `cmd` prompt, builds
  `artifacts\Enigma.TextEditor.X.Y.Z.msi` in one step:
  - it runs `git clean -dxf` first, which deletes **every file git does not track** in the repository, so commit or
    move anything new before running it;
  - it publishes the editor with `publish.ps1`, as before;
  - it packages the result, uncompressed, with Enigma.Msi, whose worker is in `packaging\windows\Enigma.Msi.Worker\`.
  The Enigma.Msi profile it was built from is kept beside the MSI, as `Enigma.TextEditor.X.Y.Z.msipkg.json`.
- **What the MSI installs:**
  - the editor, for all users, in `%ProgramFiles%\Enigma Text Editor` (`Program Files (x86)` on 64-bit Windows, since
    the package is 32-bit);
  - a shortcut named *Enigma Text Editor* on the desktop and one in the program menu;
  - an entry in *Installed apps*, *Enigma Text Editor* by Josué Clément, with the icon.
- **It replaces an earlier version installed from an MSI**, such as 1.9.0: every MSI carries the same upgrade code.
  Uninstalling it leaves your settings, the log and `instance.json` in `%APPDATA%\Enigma.TextEditor` alone.
- Building it needs Windows, the .NET 10 SDK and the WiX CLI (`dotnet tool install --global wix`). The script checks for
  all three, and for the worker, before it cleans anything. The installed editor needs the .NET 10 runtime.

### Upgrading from 1.13

- **Your settings carry over** unchanged. 1.14 adds no settings key and no file, and going back to 1.13 reads the same
  file.
- **On Windows, an MSI built from 1.14 upgrades the installed version** in place. Explorer may show the old icon on a
  shortcut until its icon cache refreshes.
- **On Linux, run `packaging/linux/install.sh` again** to pick up the new icon. Some desktops cache icons until you log
  in again.

### Dependencies

- **No change.** The Avalonia set is held back at **12.1.4**, with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.5
  is out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- Nothing else has an update.
- The Windows installer's build uses Enigma.Msi 1.7.0's worker (WixSharp_wix4 2.14.2, WiX 4.0.1 assemblies) and the
  WiX CLI. None of their files goes into the MSI.

### Compatibility

- Unchanged from 1.13.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.
- The MSI is for Windows only. On Linux the installer is still `packaging/linux/install.sh`; macOS has none.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.14.0** is a minor release under Semantic Versioning. It changes the icon and adds a Windows installer, and keeps
  every stored format and every default.

## 1.13.0 — 2026-11-02

A minor release with a file explorer. A panel on the left of the panes shows a folder's files and folders as a tree.
From it you open a file with a double-click, and create, rename and delete files and folders. The tab strip changes a
little too: a double-click on its empty part opens a new tab, and the mouse wheel scrolls it.

### The file explorer

- **A panel on the left of the panes**, hidden until you show it with the first button of the status bar,
  **View → Explorer** or Ctrl+Shift+E. The same three hide it again.
  - It is 260 px wide at first. Drag its edge to widen or narrow it, down to 160 px; the panes keep at least 240.
    Hidden and shown again, it keeps its width.
  - The button is on the status bar of the files page only. Showing the explorer from the settings page brings the
    files page back.
  - Ctrl+Shift+E gives it the keyboard: the tree, or the *Open Folder…* button when no folder is open. Esc gives the
    keyboard back to the text.
- **Open Folder…**, in the panel or the **File** menu, asks for a folder, starting in the open one, else in the folder
  of the file you are on. One folder is open at a time: opening another replaces it, and opening one shows the panel.
- **Close Folder**, in the panel or the **File** menu, empties the panel.
- **The tree** shows the folder's files and folders. The folder's name heads the panel, with its path as a tooltip.
  - Folders come first, then files, each in natural order and ignoring case, so `file2` comes before `file10`.
  - Nothing is hidden: dot files and hidden entries are listed.
  - A folder is read the first time it is expanded. A folder that cannot be read shows one row saying why:
    *Not found*, *No access* or *Cannot be read*.
- **A double-click or Enter opens a file** in the pane you are in, which takes the keyboard. It opens as with
  **File → Open…**: a binary file is asked about, and a file already open is shown. On a folder, the same keys expand
  or collapse it.
- **Refresh** reads the folder again. The explorer does not watch the disk, so after changes made outside the editor,
  press it. The folders you expanded stay expanded, and the selection stays on its entry if that is still there.
- **Its right-click menu** acts on the row you click, or on the folder itself from the empty part of the tree:
  - **New File…** and **New Folder…** create an entry in the selected folder, beside the selected file, or in the
    folder itself. The name is checked as you type it: an empty name, `.` or `..`, a path separator, a character or a
    name the system does not allow, and a name already taken are refused before you can confirm. Nothing is ever
    overwritten. The new entry is selected, and a new file, empty, opens;
  - **Rename…** (F2) starts with the current name, the part before its extension selected. A change of case alone
    works. The tabs of the renamed file, or of the files under a renamed folder, follow it with their unsaved
    changes, so a save never brings the old name back;
  - **Delete** (Delete) asks first, then moves the entry to the Recycle Bin on Windows or the trash on Linux. If the
    trash refuses the entry, a second question offers to delete it for good; where there is no trash, that is the
    only question. Both questions have *Cancel* as their default, so an Enter typed too soon deletes nothing.
- **The tabs of deleted files close**, unless they hold unsaved changes: those stay open, and a save writes the file
  again.
- **When an operation fails**, for a file in use or a name taken in the meantime, an error says so, and the folder is
  read again.
- **Nothing is remembered** from one run to the next: the explorer starts hidden, at its first width, with no folder.
- **Help → Key Bindings** lists the explorer's keys under *Files & tabs*, and Ctrl+Shift+E and Esc under
  *Application*.

### The tab strip

- **A double-click on the empty part of a pane's tab strip**, right of the last tab or below the tabs, opens a new
  untitled document in a new tab at the end of that pane, as **File → New** does. That pane takes the keyboard, even
  when it was not the one you were in.
  - A double-click on a tab, its **×** or the strip's scrollbar opens nothing.
  - **Help → Key Bindings** lists it under *Files & tabs*.
- **The mouse wheel scrolls a tab strip** too narrow for its tabs, sideways: down towards the later tabs, up towards
  the first. It stops at both ends.
  - In 1.12, only Shift and the wheel, a sideways swipe or the scrollbar moved it. Those work as before, and a notch
    moves the strip as far with Shift as without.

### Upgrading from 1.12

- **Your settings carry over** unchanged. 1.13 adds no settings key and no file: the explorer remembers nothing
  between runs. Going back to 1.12 reads the same file.
- **A 1.12 window still open takes the files of a 1.13 launch**, since handing files to the running window has not
  changed. Close every window to start using 1.13.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **No change.** The Avalonia set is held back at **12.1.4**, with Enigma.Avalonia.Desktop 1.3.0. Avalonia 12.1.5
  is out, but the set moves as a whole, and Enigma.Avalonia.Desktop has not moved.
- AvaloniaEdit 12.0.0 is the latest. Microsoft.Extensions.Hosting stays at 10.0.14: its 11.0.0 is a release candidate
  only, and is not taken. Nothing else has an update.

### Compatibility

- Unchanged from 1.12.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.
- **Where a deleted entry goes:**
  - on Windows, the Recycle Bin;
  - on Linux, the trash, through `gio trash` where it is installed. Without it, the trash in your home folder, which
    takes only entries on the same drive as your home: for an entry elsewhere, you are offered a permanent delete;
  - on macOS, the trash is not used yet: a delete asks once, for a permanent delete.
- Handing files to the running window is still built for Windows and Linux, and has not been tried on macOS.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.13.0** is a minor release under Semantic Versioning. It adds a file explorer and a new tab on a double-click of
  the tab strip, makes the mouse wheel scroll the tab strip, and keeps every stored format and every default.

## 1.12.0 — 2026-10-31

A minor release with two additions. In 1.11 a tab dropped near an edge of a pane split that pane. Now files dropped
there from outside the editor do the same, with the same highlight. And the status bar has a button for the font size.

### Splitting a pane with dropped files

- **Drop files near an edge** of a pane's text or hex view: the top, the right, the bottom or the left. That pane
  splits on that side, and the files open in the new half, which takes the keyboard.
  - "Near" means within the outer quarter of the pane's width or height, as for a tab. In a corner, the edge the
    pointer is nearer to wins.
  - The split is even, as `Ctrl+W v` and `:sp` split.
- **One split for all of them.** Every file opens in the new pane, in the order they were dropped, and the last one is
  shown.
- **The highlight shows where they go.** Near an edge, only the half of the pane the new pane will take is
  highlighted, with the same accent wash and ring as a dragged tab. Over a pane's tabs or the middle of its text, the
  whole pane is highlighted. In 1.11, files carried over a pane were not highlighted at all.
- **Opening in a pane works as before.** Dropped on a pane's tabs, or on the middle of its text, the files open in
  that pane.
- **A pane with no tab has no edges.** The window's only pane, showing "No file is open", takes the files whole, with
  no split: a split would leave that empty pane beside them.
- **What the split pane keeps:**
  - a fresh tab stays where it is, and the files open beside it, in the new pane;
  - a file the split pane already shows opens in the new pane too, as `:vsp file` gives: one file in two panes.
- **When nothing can open, nothing splits.** If no file is among what is dropped (only folders, or paths that are
  gone), the layout stays as it is and the status line names them, as for any drop.
- **When every file is refused**, such as a binary file you choose not to open, the new pane closes again and the
  pane that was split takes the keyboard back, as after `:split file`.
- **Text dragged over a pane** is not highlighted, and is still dropped into the text where you release it.
- **Help → Key Bindings** lists it under *Files & tabs*.

### The font size on the status bar

- **A new button, last on the right**, reads `Font Size: 14`. Pressed, it lists the sizes 8 to 16, then 18, 20, 24,
  28, 32 and 36.
  - The current size is checked, and the default reads `14 (default)`: choosing it is the reset.
  - A size that is not in the list, such as 17 after a zoom, is added in its place and checked, so the list always
    shows where the text is.
- **Choosing a size resizes the text at once** in every editor and in the hex view, and the size is remembered, as
  with **View → Zoom In / Zoom Out / Reset Zoom** (Ctrl+=, Ctrl+-, Ctrl+0) and the settings page.
- **It follows the other ways in.** A zoom key, the settings page or its *Reset to defaults* changes the button and
  the check too. Sizes from 6 to 72 stay reachable through those.
- **It shows for any open tab**, text or hex, since the hex rows use the font size too. With no tab open, it hides with
  the rest of the bar's right-hand items.
- **The keyboard stays in the pane.** The button never takes the focus, and the keyboard goes back to the text when
  the list closes, as for the bar's other buttons.

### Upgrading from 1.11

- **Your settings carry over** unchanged. 1.12 adds no settings key and no file: the button writes the font size the
  zoom keys and the settings page already wrote. Going back to 1.11 reads the same file.
- **A 1.11 window still open takes the files of a 1.12 launch**, since handing files to the running window has not
  changed. Close every window to start using 1.12.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **No change: every package is at its latest stable version.** That includes:
  - the Avalonia set at 12.1.4, with Enigma.Avalonia.Desktop 1.3.0;
  - AvaloniaEdit 12.0.0;
  - Microsoft.Extensions.Hosting 10.0.14. Its 11.0.0 is a release candidate only, and is not taken.

### Compatibility

- Unchanged from 1.11.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.
- Handing files to the running window is still built for Windows and Linux, and has not been tried on macOS.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.12.0** is a minor release under Semantic Versioning. It adds splitting a pane by dropping files near its edge,
  and a font size button on the status bar, and keeps every stored format and every default.

## 1.11.0 — 2026-10-30

A minor release about where a dragged tab goes. In 1.10 a tab dragged onto another pane moved into it. Now, dropped
near an edge of a pane, it splits that pane on that side and goes into the new half. That works on the pane it came
from too.

### Splitting a pane with a dragged tab

- **Drop a tab near an edge** of a pane's text or hex view: the top, the right, the bottom or the left. That pane
  splits on that side, and the tab goes into the new half, which takes the keyboard.
  - "Near" means within the outer quarter of the pane's width or height. In a corner, the edge the pointer is nearer
    to wins.
  - The split is even, as `Ctrl+W v` and `:sp` split.
- **The highlight shows the new pane.** Near an edge, only the half of the pane the new pane will take is
  highlighted, with the same accent wash and ring as a move. Over the middle, the whole pane is highlighted, as in
  1.10.
- **Moving works as before.** Dropped on a pane's tabs, or on the middle of its text, a tab moves into that pane. The
  tab strip never splits.
- **The tab's own pane splits too**, as long as it keeps another tab.
  - A pane's only tab shows no highlight near that pane's edges, and dropping it there changes nothing. The pane
    would be left empty and close, and the layout would end up as it was.
  - The middle of its own pane still moves nothing.
- **The new pane gets the tab itself**, as a move does: its caret, its scroll position and, in the hex view, its row.
- **A file the pane already shows** still splits off into the new pane. That pane starts empty, so a file is never
  shown twice in one pane.
- **A pane left without tabs closes**, as after a move.
- **Escape cancels the drag**, as before, and nothing splits.
- **Help → Key Bindings** lists it under *Panes*.
- **The keys are unchanged.** `Space mh`, `mj`, `mk` and `ml` still move a tab only to a pane that is already there.
  Splitting with a tab is done by dragging.

### Upgrading from 1.10

- **Your settings carry over** unchanged. 1.11 adds no settings key and no file, and going back to 1.10 reads the
  same file.
- **A 1.10 window still open takes the files of a 1.11 launch**, since handing files to the running window has not
  changed. Close every window to start using 1.11.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **No change: every package is at its latest stable version.** That includes:
  - the Avalonia set at 12.1.4, with Enigma.Avalonia.Desktop 1.3.0;
  - AvaloniaEdit 12.0.0;
  - Microsoft.Extensions.Hosting 10.0.14. Its 11.0.0 is a release candidate only, and is not taken.

### Compatibility

- Unchanged from 1.10.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.
- Handing files to the running window is still built for Windows and Linux, and has not been tried on macOS.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.11.0** is a minor release under Semantic Versioning. It adds splitting a pane by dropping a tab near its edge,
  and keeps every stored format and every default.

## 1.10.0 — 2026-10-30

A minor release about where a document goes. A tab can move to another pane, with `Space` and a direction or by
dragging it there. A file opened from the system while the editor is running, by a double-click or *Open with*, now
opens as a tab in the window you used last, instead of in a second window.

### Moving tabs between panes

- **`Space mh`, `mj`, `mk` and `ml`** move the tab you are on to the pane on the left, below, above or on the right:
  the pane `gh`, `gj`, `gk`, `gl` would reach. That pane takes the keyboard. They work from a hex tab too, and over a
  selection. With no pane on that side, they do nothing.
- **Dragging a tab** from its strip onto another pane moves it there too. You can drop it anywhere on that pane: its
  tabs, its text, its hex view or its empty placeholder.
  - The drag starts once the pointer has moved a few pixels. A plain click still shows the tab, and the **×** still
    closes it.
  - While you drag, the pointer is a move cursor, and the pane the tab would land on is highlighted with a faint wash
    of the accent colour inside an accent ring.
  - **Escape cancels the drag**, without leaving Vim's insert or visual mode. Releasing the tab over its own pane, or
    outside the panes, moves nothing.
  - Files dragged in from another application still open where they are dropped, as before.
- **The tab itself moves**, with its caret, its scroll position and, in the hex view, its row. It goes to the end of
  the other pane's tabs.
- **A file the other pane already shows** does not get a second tab there. That pane's tab is shown and the moved
  one goes away. The file stays open, and nothing is asked.
- **A pane left without tabs closes**, as closing its last tab would close it.
- **Help → Key Bindings** lists both under *Panes*.

### Files opened while the editor is running

- **The open window takes them.** Some launches name files: a double-click, *Open with*, the Linux launcher, or
  `enigma-text-editor notes.txt` in a terminal. While the editor is running, such a launch hands its files to the
  window you used last and ends. The files open there as tabs, and that window comes to the front, maximised again if
  it was. Before, each such launch started a window of its own.
- **Where they open:** in the pane with the keyboard, on the files page even if the settings page was showing.
  - A fresh untitled tab gives its place to the first file, as it does for a dropped file; an untitled tab you have
    typed in is kept.
  - A name that does not exist yet opens an empty document, as it does on the command line.
- **Several windows still.** Started without a file, the editor opens a new window, so several can run side by side.
  Files go to the one you used last.
- **Nothing is lost.** If that window has gone, or does not answer within a few seconds, the launch opens its own
  window with the files, as before.
- **Only your own launches reach it.** Each window listens on a named pipe that only your user account can connect
  to, and takes nothing from it but a list of files to open.
- **Limits:**
  - files that arrive while the window shows a dialog open behind that dialog;
  - files that arrive while the window is closing close with it;
  - a folder named alongside files is left out.

### Upgrading from 1.9

- **Your settings carry over** unchanged. 1.10 adds no settings key, and going back to 1.9 reads the same file.
- **One new file, `instance.json`,** sits beside `settings.json`. It names the window used last, so that a launch
  knows where to send its files, and that window removes it when it closes. 1.9 never reads it.
- **A 1.9 window still open receives no files.** The first file you open starts a 1.10 window, and the files after it
  go there.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place. The launcher entry already hands its files to
  the editor, so nothing else changes.

### Dependencies

- **No change: every package is at its latest stable version.** That includes:
  - the Avalonia set at 12.1.4, with Enigma.Avalonia.Desktop 1.3.0;
  - AvaloniaEdit 12.0.0;
  - Microsoft.Extensions.Hosting 10.0.14. Its 11.0.0 is a release candidate only, and is not taken.

### Compatibility

- Unchanged from 1.9.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.
- Handing files to the running window is built for Windows and Linux. On macOS, Finder hands files to an application
  through Apple events, which the editor does not take, so it has not been tried there.

### Known issue

- Some lines can still lose their syntax colours after a scroll, until they are edited or scrolled out and back. The
  fix is not in this release.

### Version

- **1.10.0** is a minor release under Semantic Versioning. It adds moving tabs between panes and handing files to the
  running window, and keeps every stored format and every default.

## 1.9.0 — 2026-10-29

A minor release that brings the editor in line with the other Enigma applications. An error that nothing else handles
no longer vanishes or takes the editor down with it: it goes to the log, and a dialog says what went wrong and that the
editor is still running. The application icon now sits beside the executable as `app.ico`, and one script per platform
publishes the editor.

### Errors that nothing else handles

- **A dialog, not a silent failure or a crash.** Some failures are not handled where they happen: in a command, a key
  binding or background work. The editor now writes each one to the log and opens a *Something went wrong* dialog.
  The dialog says what failed, and that the editor is still running, so you can carry on or restart it.
- **One dialog for a burst.**
  - Errors that come while the dialog is open are counted into it ("2 more errors occurred"), rather than opening a
    dialog each.
  - After you close it, the same error is not shown again for a minute.
- **Never over a question.** While the editor is asking you something, such as whether to save changes or which
  encoding to reopen with, the dialog waits until you have answered.
- **Details for a bug report.** A collapsed *Details* section holds each error's type, message and stack trace, and
  *Copy details* puts them on the clipboard. Nothing else attached to an error is shown or copied.
- **Work started in the background reports its failures the same way.** That covers saving a setting, running an ex
  command and opening dropped files. Before, such a failure could go unseen.
- **An error that ends the process is still fatal.** It is now written to the log, and the log is flushed, before the
  process ends.
- **Cancelling is not an error.** Cancelling something, or closing the editor while work is in flight, shows nothing.

### Packaging

- **`app.ico` beside the executable.** The build and publish output now hold the application icon as `app.ico`, next
  to `Enigma.TextEditor.Desktop(.exe)`. A shortcut, a launcher or an installer can point at it.
- **Publish scripts.** Each one publishes a ReadyToRun Release build:
  - `packaging/windows/publish.ps1` and `publish.bat`, for win-x64;
  - `packaging/linux/publish.sh`, for linux-x64.

  Each runs from any directory and fails when `dotnet publish` fails. The result runs on an installed .NET 10 runtime.
  `docs/RELEASE.md` says where the output lands.

### Upgrading from 1.8

- **Your settings carry over** unchanged. 1.9 adds no settings key, and going back to 1.8 reads the same file.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- **No change: every package is at its latest stable version.** That includes:
  - the Avalonia set at 12.1.4, with Enigma.Avalonia.Desktop 1.3.0;
  - AvaloniaEdit 12.0.0;
  - Microsoft.Extensions.Hosting 10.0.14. Its 11.0.0 is a release candidate only, and is not taken.

### Compatibility

- Unchanged from 1.8.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 and AvaloniaEdit 12.0.0.

### Version

- **1.9.0** is a minor release under Semantic Versioning. It adds the error dialog and the packaging helpers, and
  keeps every stored format and every default.

## 1.8.0 — 2026-10-28

A minor release with a new application icon. The page of text gives way to an editor window: a gutter of line marks,
four lines of text with the green block cursor, and a status bar with a green mode pill along the bottom, in softer
blues on the same dark tile as the other Enigma applications. Underneath, the Avalonia set moves to 12.1.4.

### Application icon

- **The new drawing is everywhere the icon shows:** the Windows executable and taskbar, the window on every platform,
  the About dialog, and the Linux launcher.
- **The Windows icon has ten sizes instead of six.** The new ones are 20, 24, 40 and 96 pixels, so Windows no longer
  scales an image at 125 %, 150 %, 250 % or 300 % display scaling.
- **The Linux installer puts eight sizes in the icon theme instead of six**, adding 24 and 96 pixels for panels and
  launchers. The uninstaller removes all eight.
- The small sizes (16 to 32 pixels) come from a simplified drawing with heavier shapes, so they stay sharp.

### Upgrading from 1.7

- **Your settings carry over** unchanged. 1.8 adds no settings key, and going back to 1.7 reads the same file.
- **On Linux, run `packaging/linux/install.sh` again** to pick up the new icon. Some desktops cache icons until you
  log in again.
- On Windows, Explorer may show the old icon on a shortcut until its icon cache refreshes.

### Dependencies

- **The Avalonia set moves from 12.1.2 to 12.1.4**, all together:
  - Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter;
  - and, in the tests, Avalonia.Headless and Avalonia.Skia.
- **Enigma.Avalonia.Desktop moves from 1.2.0 to 1.3.0.** That release is what allows the move: it needs Avalonia
  12.1.4, and it changes no API and no theme colour.
- AvaloniaEdit stays at 12.0.0, the latest. Nothing else has an update.

### Compatibility

- Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.4 (was 12.1.2) and AvaloniaEdit 12.0.0.

### Version

- **1.8.0** is a minor release under Semantic Versioning. It changes the icon and patch-level dependencies, and keeps
  every stored format and every default.

## 1.7.0 — 2026-10-27

A minor release about colours. Links in the text — URLs and e-mail addresses — were drawn in pure blue, which is
barely legible on the dark theme's background; they now have a blue of each theme's own. The settings page's
descriptions are a step brighter, and the hex view marks its current row in the editor's selection colour.

### Colours

- **Links.** The editor still underlines URLs and e-mail addresses. Their colour changes:
  - **Dark: `#7AABFF`**, a lighter blue on the window accent's hue. It was `#0000FF`, at 1.9:1 against the
    background; it is now 7.1:1.
  - **Light: `#1F5FCC`**, 5.5:1. It was the same `#0000FF` that the light syntax colours give to keywords, so a link
    in a comment looked like a keyword.
  - Both follow a theme switch at once.
- **The settings page's descriptions** use the descriptions' grey of the rest of the window rather than the
  placeholders' fainter one. That is the line under each setting and the header's "Changes apply at once…". On a dark
  card they go from 1.7:1 to 2.9:1.
- **The hex view's current row** is filled with the editor's selection colour, in both themes. It was the operating
  system's accent colour, a saturated stripe in the dark theme.
- Nothing else changes colour: syntax highlighting, the search highlight, the selection, the minimap and the line
  numbers are as they were.

### Upgrading from 1.6

- **Your settings carry over** unchanged. 1.7 adds no settings key, and going back to 1.6 reads the same file.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- No change. The Avalonia set is held back at **12.1.2**, with Enigma.Avalonia.Desktop 1.2.0 and AvaloniaEdit 12.0.0.
  Avalonia 12.1.4 is out, but the set moves as a whole. Nothing else has an update.

### Compatibility

- Unchanged from 1.6.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.2 and AvaloniaEdit 12.0.0.

### Version

- **1.7.0** is a minor release under Semantic Versioning. It changes colours only, and keeps every stored format and
  every default.

## 1.6.0 — 2026-10-27

A minor release. A narrow rail on the left of the window holds two icons: the files, which is the split editor, and
the settings, a page that replaces the Preferences dialog. The first start asks four questions in a welcome dialog,
and a fresh install now wraps long lines, moves a splitter by 10% and writes new files with the platform's line
endings.

### Navigation rail and settings page

- **The rail** sits on the left, between the menu bar and the status bar: 44 pixels wide, icons only, each naming
  itself in a tooltip.
  - **Files**, at the top, is the split editor as before.
  - **Settings**, at the bottom, is the settings page.
- **The settings page** holds every setting, grouped into Text, Appearance, Editing and New files, each with its full
  range — what the Preferences dialog held, on a page that fills the window. It has a *Settings* header with
  *Reset to defaults*, which still asks first, and a centred column that scrolls.
- **The editor stays as it was** while the settings are shown: every tab, split, caret and scroll position is there
  when you come back.
- **Keys:** **Settings → All Settings** or **Ctrl+,** shows the page, and Esc goes back to the files. The keyboard
  follows the page: the settings page takes it, and the editor gets it back.
- **The files come back by themselves** when something opens, creates or rearranges a document while the settings are
  shown: File → New or Open, Ctrl+N, `:e`, a split, another tab. The Edit menu does nothing while the editor is hidden.
- **Help → Key Bindings** lists Ctrl+, as *Settings*, and Esc to go back to the files.

### First start

- **A welcome dialog** opens the first time the editor starts, with four choices: the theme (follow the system, light
  or dark), Vim mode, the minimap, and wrapping long lines. Each is set to its default.
- **The theme repaints the window as it is chosen.** The rest applies when the dialog closes.
- **Get started, Skip or Esc** all keep what the dialog shows, and write the settings file, so the dialog does not come
  back. Every choice can be changed later on the settings page.
- **Files named on the command line** open once the dialog has closed.
- A first start is a start with no settings file. A settings file that cannot be read is not one: it is moved aside as
  before, and no welcome is shown.

### Defaults

- A fresh install, and *Reset to defaults*, now start with:
  - **wrap long lines: on** (was off);
  - **pane resize step: 10%** (was 5%);
  - **new files' line endings: CRLF on Windows, LF on Linux and macOS** (was LF everywhere).
- The theme (follow the system), the minimap (on) and Vim mode (on) are unchanged.

### Upgrading from 1.5

- **Your settings carry over** unchanged. `settings.json` holds every setting, so the new defaults reach only a fresh
  install and *Reset to defaults*. 1.6 adds no settings key, and going back to 1.5 reads the same file.
- **The Preferences dialog is gone.** Its settings are on the settings page; **Settings → Preferences…** is now
  **Settings → All Settings**, still on Ctrl+,.
- **The editor area is 44 pixels narrower**, the width of the rail.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- Microsoft.Extensions.Hosting **10.0.13 → 10.0.14**.
- The Avalonia set is held back at **12.1.2**, with Enigma.Avalonia.Desktop 1.2.0 and AvaloniaEdit 12.0.0. Avalonia
  12.1.4 is out, but the set moves as a whole.

### Compatibility

- Unchanged from 1.5.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.2 and AvaloniaEdit 12.0.0.

### Version

- **1.6.0** is a minor release under Semantic Versioning. It adds features and keeps every stored format. One dialog
  becomes a page — the Preferences dialog is now the settings page, and its menu item is renamed — and three defaults
  change for a fresh install.

## 1.5.0 — 2026-10-23

A minor release. **Settings → Preferences…** (Ctrl+,) opens a dialog with every preference in one place, each with its
full range, and a new one: the font the editors draw a file in. The editor's text no longer runs under its scrollbars or
against the minimap.

### Preferences

- **Settings → Preferences…**, or **Ctrl+,**, opens the *Preferences* dialog. Its groups:
  - **Text**: the font and the font size;
  - **Appearance**: the theme, the minimap, and wrapping long lines;
  - **Editing**: Vim mode, and the pane resize step, any value from 1 to 50%;
  - **New files**: indenting with tabs or spaces, the indent size from 1 to 16, and LF or CRLF line endings.
- **Changes apply at once** and are remembered, as from the menu. The only button is *Close*; Esc closes it too, and
  the keyboard goes back to the editor.
- **The menu, the zoom keys and the dialog show the same settings.** A change made in one shows in the others while
  the dialog is open. A resize step the menu does not offer (anything but 2, 5 or 10%) leaves none of its items
  checked.
- **Reset to defaults** asks first, from a flyout: *Put every preference back to its default*.
- **Help → Key Bindings** lists Ctrl+, under *Application*.

### Fonts

- **The font** is chosen from the monospace faces the machine has. *Default* comes first: the faces the editor has
  always used, the first of Cascadia Mono, Consolas, JetBrains Mono, DejaVu Sans Mono, Menlo and Courier New that is
  installed. The font draws the text in every pane's editor and the hex view's rows.
- **A face that is not installed** — a settings file brought from another machine — still shows in the list, and the
  editors fall back to the default faces, so the text stays monospace.
- **The font size**, from 6 to 72, is the size Ctrl+=, Ctrl+- and Ctrl+0 change: the field and the keys move the same
  setting.
- The help dialog and the ex and search line keep the default font: they are part of the interface, not the file.

### Editor

- **The text is no longer drawn under the scrollbars.** The last line on screen used to sit half under the horizontal
  bar, and with the minimap off, the end of a long line or a wrapped row ran under the vertical bar.
- **The text stops short of the minimap**, and of the vertical scrollbar, with a small gap. Scrolled fully right, the
  end of the longest line shows whole, wrapped or not.
- **The scrollbars are drawn at full width.** With the minimap off, the vertical bar no longer shows as a thin line
  that widens under the pointer, and the horizontal bar, when a line is wider than the pane, takes its own row below
  the text.

### Upgrading from 1.4

- **Your settings carry over.** `settings.json` gains one key, `EditorFontFamily`. A 1.4 file lacks it, and starts
  with the default font.
- **Going back to 1.4** reads the file and ignores the key. If 1.4 then saves the settings, it leaves the key out, and
  1.5 starts with the default font again.
- **The scrollbars no longer auto-hide** in the editor (see *Editor*). The text area is a scrollbar's width narrower
  with the minimap off, and a scrollbar's height shorter when a line is wider than the pane.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- No package had an update outside the Avalonia set. The set is held back at **12.1.2**, with Enigma.Avalonia.Desktop
  1.2.0 and AvaloniaEdit 12.0.0. Avalonia 12.1.4 is out, but the set moves as a whole.

### Compatibility

- Unchanged from 1.4.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.2 and AvaloniaEdit 12.0.0.

### Version

- **1.5.0** is a minor release under Semantic Versioning. It adds features, keeps every stored format, and removes
  nothing. One behaviour changes: the editor's scrollbars no longer auto-hide.

## 1.4.0 — 2026-10-21

A minor release. `Space rj` and `Space rk` now move the bar between two stacked panes the way `j` and `k` point in
Vim: `j` down, `k` up. In 1.3 they went the other way.

### Panes

- **`Space rj`** moves the bar between two stacked panes **down**: the top pane grows, typed in either of them.
- **`Space rk`** moves it **up**: the bottom pane grows.
- `Space rl` and `Space rh` are unchanged: they already moved the bar right and left. So are `Ctrl+W +`, `-`, `>`, `<`
  and `g+`, `g-`, `g>`, `g<`.
- **Help → Key Bindings** lists the keys as `Space rj, Space rk` — down, up.

### Upgrading from 1.3

- **`Space rj` and `Space rk` swap meanings.** If your fingers learned 1.3's way, `Space rj` now does what `Space rk`
  did, and the other way round.
- **Your settings carry over** unchanged. 1.4 adds no settings key, and going back to 1.3 reads the same file.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- No package had an update outside the Avalonia set. The set is held back at **12.1.2**, with Enigma.Avalonia.Desktop
  1.2.0 and AvaloniaEdit 12.0.0. Avalonia 12.1.4 is out, but the set moves as a whole.

### Compatibility

- Unchanged from 1.3.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.2 and AvaloniaEdit 12.0.0.

### Version

- **1.4.0** is a minor release under Semantic Versioning. It keeps every stored format and removes nothing. One
  behaviour changes: `Space rj` and `Space rk` swap directions.

## 1.3.0 — 2026-10-21

A minor release. Space is now a leader key, and four leader keys move the bar between two panes. They need no `+`,
`-`, `<` or `>`, so they are easy to reach on any keyboard layout.

### Panes

- **Space is the leader key** in normal and visual mode.
- **`Space rk` and `Space rj`** move the bar between two stacked panes down and up.
- **`Space rl` and `Space rh`** move the bar between two side-by-side panes right and left.
- **They move the bar, not the active pane's edge.** `Space rk` makes the top pane taller whether it is typed in the
  top pane or in the bottom one, and `Space rl` makes the left pane wider from either side.
- **Which bar, how far:**
  - with panes nested, the bar that moves is the nearest one on that axis, the one `Ctrl+W +` and `Ctrl+W >` resize;
  - it moves by **Settings → Pane Resize Step**, as the other resize keys do.
- `Ctrl+W +`, `-`, `>`, `<` and `g+`, `g-`, `g>`, `g<` are unchanged: they still grow or shrink the pane that has the
  keyboard.
- **Help → Key Bindings** lists the four keys under *Panes*.

### Upgrading from 1.2

- **Space no longer moves the caret right** in normal and visual mode. It waits for the rest of a leader key, and Esc
  or a key no leader key starts with cancels it.
  - `l`, or the right arrow, moves right.
  - Behind an operator Space is still the motion it was: `d<Space>` deletes the character under the caret, as `x`
    does.
- **Your settings carry over** unchanged. 1.3 adds no settings key, and going back to 1.2 reads the same file.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- No package had an update outside the Avalonia set. The set is held back at **12.1.2**, with Enigma.Avalonia.Desktop
  1.2.0 and AvaloniaEdit 12.0.0. Avalonia 12.1.4 is out, but the set moves as a whole.

### Compatibility

- Unchanged from 1.2.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.2 and AvaloniaEdit 12.0.0.

### Version

- **1.3.0** is a minor release under Semantic Versioning. It adds features, keeps every stored format, and removes
  nothing. One behaviour changes: Space in normal and visual mode.

## 1.2.0 — 2026-10-21

A minor release. A minimap now runs beside the text, and every item on the status bar can be set with `:set`, under
Vim's names. Panes get quicker keys, and how far the resize keys move a splitter is now a setting. Dialogs take the
keyboard when they open and give it back when they close, and the status bar buttons leave it in the pane.

### Minimap

- Every text tab has a **minimap** at the right of the text, in place of the vertical scrollbar. A window marks the
  part of the document on screen, and a mark in the accent colour shows the caret's line.
- Press or drag on it, and the document scrolls there. The wheel over it scrolls the text.
- **Settings → Minimap** switches every pane back to a plain scrollbar, at once, and the choice is remembered.
- A hex tab has no minimap: the hex view scrolls its own rows.

### Panes and tabs

- **Quicker pane keys:** `g` followed by the `Ctrl+W` key, as `gh`, `gj`, `gk` and `gl` already were.
  - `g=` makes the panes the same size;
  - `g+`, `g-`, `g>` and `g<` make the active pane taller, shorter, wider or narrower.
- **`gt` and `gT`** show the pane's next and previous tab, wrapping round, as Ctrl+Tab and Ctrl+Shift+Tab do.
- **Settings → Pane Resize Step** sets how far the resize keys move a splitter: 2, 5 or 10% of the split. Any step
  from 1 to 50 can be set in `settings.json`. The default, 5%, is the step the keys always had.
- **A dropped file takes the place of a new tab.** When the pane's tab is new — untitled, empty and unchanged, as
  **File → New** or a new split leaves it — the first file dropped on it opens there, rather than beside it. Any
  other dropped files open after it, as before.

### Vim

- **`:set` for the status bar.** Each of its items is now a `:set` option, under Vim's name:
  - `expandtab` (`et`), `shiftwidth` (`sw`) and the new `tabstop` (`ts`) set the file's indentation. The status bar,
    **Tools → Indentation**, the Tab key and every pane showing the file follow;
  - `fileformat` (`ff`), `unix` or `dos`, sets the line endings;
  - `fileencoding` (`fenc`) sets the encoding the next save writes: `utf-8`, `utf-16le`, `utf-16`, `latin1`,
    `iso-8859-15`, `cp1252`, `cp1250` or `cp1251`. `bomb` and `nobomb` add or remove UTF-8's byte-order mark;
  - `filetype` (`ft`) sets the language, by its name or an extension (`python`, `cs`).

  `:set ff?`, or a bare `:set ff`, shows the value. A value the editor cannot take is refused with
  `Invalid argument`, and the options before it in the same `:set` still apply. They are not available in the hex
  view.
- **`:q` on the last tab** closes the tab and keeps the application open, with the pane saying no file is open. The
  same goes for `:q!`, `:wq`, `:x`, `ZZ`, `ZQ` and `Ctrl+W q`. `:qa`, **File → Exit** and the window's close button
  quit, as before.

### Keyboard focus

- **Dialogs take the keyboard** when they open. The default button has it ("Save changes?" opens on *Save*), or the
  dialog's own filter box or list where it has one.
  - Tab and Shift+Tab move between the buttons, and Enter or Space answers with the one that has the focus.
  - Esc cancels.
  - When the dialog closes, the keyboard goes back where it was.
- **The status bar buttons** — indentation, encoding, language and line endings — leave the keyboard in the pane, so
  typing goes on without a click in the text.

### About

- **Help → About Enigma Text Editor** has Enigma.GitClient's look: the icon, the name, the version, the commit the
  build was cut from (selectable, to copy) and the copyright. *Close*, or Esc, closes it.

### Upgrading from 1.1

- **Your settings carry over.** `settings.json` gains two keys, `ShowMinimap` and `PaneResizeStep`. A 1.1 file lacks
  them, and starts with the minimap on and a 5% step.
- **Going back to 1.1** reads the file and ignores the two keys. If 1.1 then saves the settings, it leaves them out,
  and 1.2 starts them at their defaults again.
- **`:q` on the last tab no longer quits.** Quit with `:qa`, **File → Exit** or the window's close button.
- On Linux, run `packaging/linux/install.sh` again to upgrade in place.

### Dependencies

- No package had an update outside the Avalonia set. The set is held back at **12.1.2**, with Enigma.Avalonia.Desktop
  1.2.0 and AvaloniaEdit 12.0.0. Avalonia 12.1.4 is out, but the set moves as a whole.

### Compatibility

- Unchanged from 1.1.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.2 and AvaloniaEdit 12.0.0.

### Version

- **1.2.0** is a minor release under Semantic Versioning. It adds features, keeps every stored format, and removes
  nothing. One behaviour changes: `:q` on the last tab.

## 1.1.0 — 2026-10-20

A minor release. The editor now installs on Linux with one command: it lands in your application launcher and in your
file manager's *Open With* for text files, and it comes out again just as easily. The editor itself is unchanged.

### Install on Linux

- **`packaging/linux/install.sh`** builds the editor from the repository and installs it for you. It needs no root
  and no `sudo`, and writes nothing outside your home directory:
  - the application, in `~/.local/share/enigma-text-editor`;
  - an `enigma-text-editor [file …]` command, in `~/.local/bin`;
  - a desktop entry, *Enigma Text Editor*;
  - the icon in six sizes.

  `XDG_DATA_HOME` and `XDG_BIN_HOME` are honoured.
- **The .NET runtime is bundled** by default (about 123 MB), so the editor runs whatever is installed on the machine.
  The options:
  - `--framework-dependent` builds against an installed .NET 10 runtime instead (about 44 MB). When that runtime is
    somewhere a launcher would not look, such as `~/.dotnet`, the desktop entry carries its location;
  - `--from DIR` installs a folder you published yourself;
  - `--rid` picks another runtime identifier.
- **Open With.** The desktop entry hands files to the editor, so it is offered for text files: plain text, source
  code, configuration. Each file opens in a tab. It does not make itself the default for anything.
- **Upgrade in place:** run the installer again. A new build is staged beside the old one and swapped in, so a failed
  build leaves the installed version as it was.
- **`packaging/linux/uninstall.sh`** removes those four things and nothing else. Your settings and the log, in
  `~/.config/Enigma.TextEditor`, stay as they are.

### Upgrading from 1.0

- **Nothing you saved changes.** Settings and the log stay where they are, in the same format, and going back to 1.0
  keeps everything.
- A 1.0 build you published yourself can be installed as it is, with `install.sh --from <folder>`.

### Dependencies

- No package had an update outside the Avalonia set. The set is held back at **12.1.2**, with Enigma.Avalonia.Desktop
  1.2.0 and AvaloniaEdit 12.0.0. Avalonia 12.1.4 is out, but the set moves as a whole.

### Compatibility

- Unchanged from 1.0.0: Windows 10/11, Linux (X11) and macOS; .NET 10; Avalonia 12.1.2 and AvaloniaEdit 12.0.0.
- The installer is for Linux. On Windows and macOS, run a published folder as before.

### Version

- **1.1.0** is a minor release under Semantic Versioning. It adds the Linux installer, keeps every stored format, and
  removes nothing.

## 1.0.0 — 2026-10-20

The first release: a desktop text editor driven by Vim's keys. It has tabs, panes that split any way you like, and
syntax highlighting. It reads and writes each file in its own encoding, line endings and indentation, and has a
read-only hex viewer for files that are not text. It runs on Windows, Linux and macOS from the same code.

### Tabs and panes

- Each pane holds its documents as tabs. A dot marks unsaved changes.
- Close a tab with its **×**, a middle click or Ctrl+F4. Ctrl+Tab and Ctrl+Shift+Tab move between tabs.
- **Split** right or down from the **View** menu, `Ctrl+W v` / `Ctrl+W s`, or `:vs` / `:sp`. The new pane opens a
  new untitled document, or the file you name (`:sp notes.txt`). `:vne` and `:new` do the same without a file.
- Close a pane, keep only this one, make them all the same size, or move to the next one, from the View menu or
  with `Ctrl+W c`, `o`, `=` and `w`. `Ctrl+W +`, `-`, `>` and `<` resize.
- `Ctrl+W h`, `j`, `k`, `l`, or just `gh`, `gj`, `gk`, `gl`, move to the pane on that side. With several panes, the
  one with the keyboard has an accent frame.

### Vim

- The editor starts in NORMAL mode, with motions and counts, operators and text objects, visual and line-visual
  modes, `.` to repeat, registers and macros. The mode shows on the status bar.
- **Search** with `/` and `?`, `n`, `N`, `*` and `#`. Every match is highlighted as you type and after Enter, in
  every pane, until `:noh`.
- **Substitute** with `:s/pattern/text/[g][i]` over a range: `%`, `'<,'>` or line numbers.
- **`:set`** options: `ignorecase`, `smartcase`, `wrapscan`, `hlsearch`, `incsearch`, `expandtab`, `shiftwidth`.
- **Shared across panes:** the registers, the last search and the last `f`/`t`. Yank in one pane, put in another.
- **Ex commands** for files and tabs, with Vim's abbreviations (`:vsp`, `:clo`):
  - `:w [file]`, `:wq`, `:x`, `ZZ`, `:wa` to save;
  - `:q`, `:q!`, `ZQ`, `:qa`, `:qa!` to close or quit;
  - `:e` (the file dialog) and `:e file`;
  - `:enew` and `:enew!`;
  - `:bn` and `:bp`.
- **Help → Key Bindings** (F1, or `:help`) lists every command, by section.
- **Settings → Vim Mode** switches Vim off: the keys then type, as in any editor. While it is on, the menus and the
  editor's right-click menu show the Vim keys of the commands that have them.

### Files

- Open files with **File → Open…** (several at once), by dropping them on a pane, or by naming them on the command
  line. A name that does not exist yet, in a folder that does, opens an empty document the first save creates.
- **Encodings.** A byte-order mark is honoured; otherwise valid UTF-8 is read as UTF-8, and anything else as
  Windows-1252.
  - **Tools → Reopen with Encoding…** reads the file again in another encoding.
  - **Change File Encoding…** sets the one it is saved in.
  - On offer: UTF-8 with or without BOM, UTF-16 LE/BE, Windows-1252, ISO-8859-1, ISO-8859-15, Windows-1250 and
    Windows-1251.
  - A save into an encoding that cannot hold the text is refused, naming the first such character with its line
    and column. The file is left untouched.
- **Line endings.** LF or CRLF, as the file has them. **Tools → Line Endings** changes them for the next save.
- **Indentation.** Tabs or spaces, and how many, are read from the file, with the default from **Settings** when it
  does not say. **Tools → Indentation** changes what Tab and `>>` insert.
- **Unsaved changes are never lost silently.** Closing a document, or quitting, asks *Save*, *Don't save* or
  *Cancel* for each one with changes.
- The **right-click menu** has Undo, Redo, Cut, Copy, Paste, Delete and Select All.

### Syntax highlighting

- Every language TextMateSharp ships a TextMate grammar for, chosen by the file's extension.
- **Tools → Set Language…**, or the language on the status bar, picks another one, filtered as you type.
- Colours follow the theme.

### Hex viewer

- A file that looks binary opens with a question: the read-only **hex viewer** (the default), as text anyway, or
  not at all.
- A file over 32 MB, the largest the editor opens as text, is offered the viewer alone.
- **File → Open as Hex…** opens any file there directly, whatever its size. **Tools → Reopen as Hex** and
  **Reopen as Text** switch a tab between the two.
- Rows are 16 bytes, `hexdump -C` style, read from the file as you scroll. With Vim on, `j`, `k`, `gg` and `G` move
  through them, and `:q` and the pane commands work as in a text tab.

### Status bar, settings and help

- **The status bar** shows, left to right, the Vim mode, the line and column, the indentation, the encoding, the
  language and the line endings. The last four are buttons that change them.
- **Settings** apply at once and are remembered:
  - the theme: light, dark, or following the system;
  - Vim mode;
  - word wrap;
  - the indentation and line endings a new document starts with.
- **View → Zoom In / Zoom Out / Reset Zoom** (Ctrl+=, Ctrl+-, Ctrl+0) sets the font size, between 6 and 72, in
  every pane and the hex viewer.
- **Help → About Enigma Text Editor** shows the version and the commit the build was cut from.

### Your data

- Your preferences are kept in `settings.json`, in your per-user application-data folder (`%APPDATA%` on Windows,
  `~/.config` on Linux).
  - A key the file lacks keeps its default.
  - A file that cannot be read is moved aside to `settings.invalid.json`, and the editor starts with the defaults.
- A log is written beside it, in `logs/app.log`: one file per day, two weeks kept.
- The editor stores nothing else. Your documents are only ever the files you open and save.

### Compatibility

- Windows 10/11, Linux (X11) and macOS, from the same code.
- .NET 10: bundled with a self-contained build, or installed, for a framework-dependent one.
- Built on Avalonia 12.1.2 and AvaloniaEdit 12.0.0.
- Settings written by the development builds (0.1.0) load as they are.

### Version

- Initial release: **1.0.0**.

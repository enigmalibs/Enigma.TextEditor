# FEATURE-8652 — Enigma shell window

**Status:** IN PROGRESS
**Type:** FEATURE
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

The editor's window is the `ShellWindow` of Enigma.Avalonia.Desktop 1.6.0: a title bar of its own with the icon, the title and three buttons, and the library's places for the menu, the navigation bar and the status bar. A *Shell* section on the settings page customizes them.

## Context & constraints

- `MainWindow` is a plain `Window`. It lays out its menu, rail, status bar and the three dialog hosts itself.
- The editor area must stay in the visual tree: its panes hold the carets, the scroll and the highlighting. The settings page hides it and does not replace it.
- `ShellWindow.StatusBar` is a property: an element of the window named `StatusBar` would hide it, and warnings are errors.
- The window's own theme for `NavigationItem` and its `PaneSize` would defeat the display modes of 1.6.0.
- The library draws the window's corners on X11 only. On Windows and macOS they are the system's. Its window has not been run on those two yet.
- On X11 the shadow takes 40 px around the window.
- Core never references Avalonia: the settings have their own enums, which Desktop maps.
- `SettingsMenuViewModel` is the one place where a setting is applied and written.

## Decisions

| Decision | Rationale |
|---|---|
| The library's shell, and none of its right panel | Asked for. The app's own panel is unchanged, and the title bar has no button for one |
| No navigation service | It would take the editor area out of the window on each change of page |
| The rail through `AddNavigationBar` | It gives the rail the shape of the side it is on, now and when the side changes |
| By default: the menu below the title bar, the rail on the left with small icons and tooltips, the title and the status bar shown | Asked for |
| Corner radius 6 | The window can have one; "relatively small", the library's own default being 8 |

## PHASE01 — Enigma.Avalonia.Desktop 1.6.0

**Status:** DONE

### Steps

1. `Directory.Packages.props`: 1.4.0 → 1.6.0, and its comment.
2. Correct whatever the new version breaks or makes wrong.

### Acceptance criteria

- No warning, and no failing test that the baseline does not have.

## PHASE02 — Shell window & menu bar

**Status:** TODO

### Steps

1. `MainWindow` derives from `ShellWindow`, with the icon in its title bar and a corner radius of 6.
2. The menu goes in `MenuBar`, below the title bar.
3. The window's three hosts are replaced by the shell's; the dialog's sizes and its Tab cycle move to `DialogHost`.

### Acceptance criteria

- The title bar shows the icon and the title, which follows the document.
- The menu is under the title bar, and every shortcut and access key works as before.
- Every dialog, its keyboard included, behaves as before.
- There is no right panel of the shell's, and no button for one.

## PHASE03 — Title bar buttons

**Status:** TODO

### Steps

1. `IThemeService` says whether the dark theme is on screen, and when that changes.
2. A command switches to the other theme, and writes it as the menu does.
3. Three buttons on the right of the title bar: theme, about, settings.

### Acceptance criteria

- The theme button switches to the theme that is not on screen, from *System* too; its icon and its tooltip follow every change, the system's included.
- The About button opens the About dialog, and the settings button shows the settings page.
- A click leaves the keyboard where it was. Each button has a tooltip and an accessible name.

## PHASE04 — Shell navigation bar

**Status:** TODO

### Steps

1. The rail is added with `AddNavigationBar`: on the left, `SmallIconWithTooltip`.
2. The window's own theme for the items goes; their accessible name is set with them.

### Acceptance criteria

- The rail is 44 wide, between the menu and the status bar, with icons, tooltips and accessible names.
- The pages change as before, by the rail, the menu and the keyboard.

## PHASE05 — Shell status bar

**Status:** TODO

### Steps

1. The bar is a `ShellStatusBar`: the toggles, the mode and the message line on the left, the document's items on the right.
2. Its items fill its height, and the message line takes the room that is left.

### Acceptance criteria

- The bar shows the same items in the same order, 26 high.
- A long message ends with an ellipsis and never covers the items on the right.
- The buttons are pressed over the whole height of the bar.

## PHASE06 — Shell settings

**Status:** TODO

### Steps

1. Core: the place of the menu, the side and the display of the navigation bar, the title, the status bar and the corner radius, with their defaults and validation.
2. Desktop: observable shell preferences, set by `SettingsMenuViewModel` and followed by the window.
3. *Reset to defaults* resets them too.

### Acceptance criteria

- Each setting changes the window at once, is written, and is there at the next start.
- A settings file of 1.27 loads, with the defaults of the new keys. An unknown value is refused as for the other settings.
- A hidden status bar comes back while a `:` or `/` line is typed.
- With the menu in the title bar and a long title, the whole menu can be reached at the window's default width.

## PHASE07 — Shell section on the settings page

**Status:** TODO

### Steps

1. A *Shell* card with a row for each setting.
2. README and the welcome dialog's wording.

### Acceptance criteria

- Each row shows its setting, changes it, and follows a change made elsewhere and the reset.
- The corner radius is offered on Linux only, where it has an effect.

## Out of scope

- The right panel of the shell.
- Hiding the menu bar or a button of the title bar.
- Remembering the size of the window.
- Running the window on Windows and macOS.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What "all that" covers in the settings | Menu, navigation bar, title, status bar, corner radius | What the request describes and the shell can change | A switch for each button: they were asked for; the menu hidden: some commands are only there |
| The status bar hidden while Vim is on | It shows while a command or a search is typed | The line would otherwise be typed unseen | No switch for the bar; the bar at each message, which would leave it always there |
| The corner radius as a setting | Yes, on Linux only | It is part of the shell, and does nothing elsewhere | Shown everywhere, without effect |
| The theme button under *System* | The opposite of what is on screen, as a fixed theme | The button always does what it shows; *System* stays in the menu and the settings | Three states in turn: one of them would change nothing on screen |
| The name of the section | *Shell* | The request's word | *Window* |

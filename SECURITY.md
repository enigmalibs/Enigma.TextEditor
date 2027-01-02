# Security Policy

Enigma.TextEditor is a desktop text editor that opens whatever file it is given — text, binary, or neither — decodes
it, colours it with syntax grammars, and writes it back over the original. A defect in it could let a crafted file
crash or hang the editor, show you something other than what the file holds, or corrupt a file when it is saved.
Vulnerability reports are taken seriously and handled with priority.

## Supported versions

Security fixes are provided for the latest released version. Enigma.TextEditor follows
[Semantic Versioning](https://semver.org/), and users are encouraged to stay current with the newest release.

| Version | Supported          |
|---------|--------------------|
| 1.29.x  | :white_check_mark: |
| 1.28.x  | :x:                |
| 1.27.x  | :x:                |
| 1.26.x  | :x:                |
| 1.25.x  | :x:                |
| 1.24.x  | :x:                |
| 1.23.x  | :x:                |
| 1.22.x  | :x:                |
| 1.21.x  | :x:                |
| 1.20.x  | :x:                |
| 1.19.x  | :x:                |
| 1.18.x  | :x:                |
| 1.17.x  | :x:                |
| 1.16.x  | :x:                |
| 1.15.x  | :x:                |
| 1.14.x  | :x:                |
| 1.13.x  | :x:                |
| 1.12.x  | :x:                |
| 1.11.x  | :x:                |
| 1.10.x  | :x:                |
| 1.9.x   | :x:                |
| 1.8.x   | :x:                |
| 1.7.x   | :x:                |
| 1.6.x   | :x:                |
| 1.5.x   | :x:                |
| 1.4.x   | :x:                |
| 1.3.x   | :x:                |
| 1.2.x   | :x:                |
| 1.1.x   | :x:                |
| 1.0.x   | :x:                |

## Reporting a vulnerability

**Please do not report security vulnerabilities through public GitHub issues, discussions, or pull requests.**
Public disclosure before a fix is available puts every user at risk.

Instead, use **GitHub's private vulnerability reporting**:

1. Go to the repository's **Security** tab.
2. Select **Report a vulnerability** to open a private advisory.
3. Include as much detail as you can — the affected version, the component involved, a description of the issue,
   and, where possible, a minimal reproduction and its impact.

This keeps the report private between you and the maintainers while it is triaged and fixed.

## What to expect

- Your report will be acknowledged and triaged as promptly as possible.
- The issue will be investigated and, once confirmed, a fix prepared and released.
- Coordinated disclosure is preferred: please allow a reasonable period for a fix to ship before any public
  discussion of the vulnerability.
- Your contribution will be credited in the resulting advisory unless you ask to remain anonymous.

## Scope

The following are in scope:

- the way Enigma.TextEditor reads a file: the binary and size checks, the encoding detection and decoding, and the
  hex viewer, in a tab or beside the text, including the bytes it copies to the clipboard from a selection and the
  1 MB limit on those copies;
- the way it follows the open files on the disk: it looks at each of them twice a second and, when another program has
  changed one, reads it again and puts its new text in the tab, without asking;
- the way it writes a file back, in its encoding and with its line endings: the temporary file it writes beside it
  (`.<name>.<random>.tmp`), the metadata it carries over, and the move that puts it in the file's place;
- the file explorer: how it lists a folder, the names it accepts for a new or renamed file or folder, how it creates,
  renames and deletes them, and how it moves them to the Recycle Bin or the trash — on Linux by running `gio trash`,
  or by writing into the trash under `$XDG_DATA_HOME/Trash`;
- the syntax highlighting it runs over a file's text;
- the Markdown preview: how it reads a text and lays it out; what a link in it can open, which is a web page or an
  e-mail address (`http`, `https`, `mailto`, handed to the system on a click), a heading, or a file in a tab, and never
  a path on another machine; and the images it reads, without being asked, from files found from the document's folder,
  with the limits on their size. It makes no network request;
- the Vim engine's handling of what is typed into it, including search and substitution patterns;
- the way it reads and writes its settings file, its logs (`app.log`, and `early-errors.log` for a failure before the
  log is ready), and its session: `session.json`, which holds the explorer's folder and names, in the `unsaved` folder
  beside it, the file holding the text of each unsaved change — both written every few seconds in the background while
  the editor runs; what it reopens from them at the start, the explorer's folder included; and `session.lock`, which
  decides the window that keeps it;
- the error dialog it shows when a failure is not handled elsewhere: what that dialog shows and what *Copy details*
  puts on the clipboard;
- the way a running window takes files from a later launch: the named pipe each window listens on, who may connect
  to it, how it reads a request and what it opens from one, and the `instance.json` file that names the window used
  last;
- the Linux install and uninstall scripts in `packaging/linux`: what they write into your home directory, what they
  remove, and the desktop entry they generate;
- the Windows installer built by `packaging/windows/buildmsi.ps1`: what the script deletes before it builds
  (`git clean -dxf`), the Enigma.Msi profile it writes, and what the MSI installs: the editor for all users under
  `%ProgramFiles%\Enigma Text Editor`, its desktop and program-menu shortcuts, and what uninstalling it removes.

Issues rooted in Avalonia, AvaloniaEdit, TextMateSharp and its grammars, SkiaSharp or the .NET runtime should also be
reported to those projects.

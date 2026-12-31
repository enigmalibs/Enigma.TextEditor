# CODE-REVIEW-08A9 — [Critical] Unread session overwritten

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-08a9-unread-session`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **EXC-01** (Critical) of `docs/review/2026-12-31-solution.md`: a session that could not be read is overwritten, and its unsaved texts are deleted.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Core/Sessions/SessionFile.cs:248`
  - `src/Enigma.TextEditor.Core/Sessions/SessionFile.cs:185`
  - `src/Enigma.TextEditor.Core/Sessions/SessionFile.cs:430`
  - `src/Enigma.TextEditor.Desktop/Services/SessionStore.cs:86`
- **Consequence:** a session file or an unsaved text that another program holds for a moment (a backup, an antivirus, a sync client) or that has lost its read permission is reported in the log only. The editor starts empty, and within five seconds the autosave writes the empty session and deletes every unsaved text the new session does not name. Text the user never saved is gone, without a message. Reproduced with a test.
- **Rule:** review-standards `reference/exceptions.md` §Catch blocks (a failure on a save path must not lose data).

## Steps

The fix: never replace what could not be read. Try again briefly; then set the session and the texts that were not read aside under the quarantine names; when that fails too, write no session in this run, so that closing asks about unsaved changes. Say it on the status line.

1. `SessionFile.Read`: after a read failure, set the session file and its texts folder aside, as for an invalid session; tell in the result whether everything that was not read is now safe.
2. `ReadTexts`: a text that cannot be read or decoded is moved to the quarantined texts folder instead of being left for the next write to delete.
3. `SessionStore.Load`: try a failed read again a few times, a fraction of a second apart (it already runs off the UI thread). When something unread could not be set aside, `Save` refuses for the rest of the run.
4. Tell the user on the status line what was not restored and where it was set aside.
5. Tests in Core (`SessionFileTests`, `SessionTextFilesTests`) and Desktop (`SessionStoreTests` or the start-up tests).

## Acceptance criteria

- An unreadable session file followed by a save: the old session and each of its texts are still on the disk.
- One unreadable text among several: the others are restored, and the unreadable one is still on the disk after the next save.
- When nothing can be set aside, no save replaces the session, and a close asks about unsaved changes.
- The user is told; a session that reads well behaves as before.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- Restoring from the set-aside files by itself: they are kept for the user.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What to do with a session that cannot be read | Try again, set it aside, and write nothing when that fails | No text is ever deleted unread, and the editor still starts | Never writing after any failed read (the user would lose this run's session too); asking in a dialog at start |
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |

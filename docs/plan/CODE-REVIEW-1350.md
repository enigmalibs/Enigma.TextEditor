# CODE-REVIEW-1350 — [Low] IsOwner takes the session lock

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-1350-session-claim`
**Run:** feature/2026-12-31-packages-review-release

## Objective

Close finding **STYLE-01** (Low) of `docs/review/2026-12-31-solution.md`: `SessionStore.IsOwner` takes the session lock when it is read.

## Context & constraints

- **Locations** (at `55bea7a`):
  - `src/Enigma.TextEditor.Desktop/Services/SessionStore.cs:50`
- **Consequence:** carried over from the review of 2026-11-19: a property that reads like a question creates a folder and claims a lock, so who owns the session depends on who asks first.
- **Rule:** review-standards `reference/style.md` §Naming.

## Steps

The fix: an explicit `TryClaim()` called once by the start; `IsOwner` only reports.

1. `ISessionStore.TryClaim()`, called where the start loads the session; `IsOwner` becomes a plain property.
2. Adapt the callers and the tests.

## Acceptance criteria

- Reading `IsOwner` touches nothing.
- One instance owns the session, as before.
- The build has no warning, and the suite has no failure the run's baseline does not have.

## Out of scope

- The lock's own format.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which kind of item | One `CODE-REVIEW` item for this finding | The request asks for one roadmap item per issue, with its severity in the title | One item with a phase per finding, the house default |

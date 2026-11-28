# Handoff: Review 07 fixes (for Review 08)

- **Author:** Codex
- **Reviewer:** Claude Code
- **Date:** 2026-11-28
- **Branch:** `fix/review-07`
- **Baseline:** `main` at `89a7e70`

This is the developer's handoff for [Review 07](review-07.md), not an independent approval.

## Required findings

- **S15:** Identity no longer restricts the characters in the email-backed username.
  HTTP email validation and Identity's unique-email validation remain enabled.
  Real API tests register and sign in with apostrophe and plus-tagged addresses.
- **S16:** `useTasks.remove` removes the local row when deletion returns `ApiError` 404.
  Other failures still propagate to the confirmation dialog and keep the row.
  The new UI test checks the stale row and dialog disappear, another row survives,
  the visible count updates, and the success notice appears. The existing 500 test
  continues to verify error feedback and retention.
- **S17:** one pure refactor commit, `c3bc0e9`:
  - registration errors use `ValidationProblems.Create`, preserving status and problem metadata
  - both transport and response-body failures use `networkFailure`, preserving abort errors
  - Domain and Application create/update signatures consistently use title, description,
    due date, then status; adapters and call sites follow the same order
  - unused frontend `me` member and test stub removed; the protected server endpoint remains
  - status counts are generated from `statuses`
  - authentication text and input metadata come from one copy object selected by mode

The C# test call arguments were mechanically reordered to match the refactored internal
signatures; their assertions and scenarios were retained. No HTTP task contract changed.
The original frontend tests and browser scenarios retained their assertions; only the dead
`me` test stub was removed during S17.

## Additional findings

- **N19:** registration still returns 201 and the created public user, with no misleading
  `Location: /api/auth/me`. Registration still does not sign in. The existing registration
  flow test now requires no Location header, and the README documents it.
- **N20:** the health comment states the deliberate liveness-only behavior.
- **N21:** `dotnet format` ran over the solution in a dedicated formatting commit,
  `f8c5f7b`. API import order is consistent; AuthController was ordered by the S17
  helper import change, and Program's imports were ordered in the formatting commit.
- **N22:** comment documents UTC as the sample-date reference and local browser dates
  for overdue badges. The seed's existing UTC behavior is retained deliberately.
- **N28:** one module-level date formatter and one overdue calculation per rendered task.

## Test-first evidence

| Finding | Red commit | Green commit | Observed failure before the fix |
| --- | --- | --- | --- |
| S15 | `7d6ce34` | `96c15a8` | Apostrophe registration returned 400 instead of 201; plus address already passed |
| S16 | `5a9dbca` | `cd3b4cf` | The already-deleted task remained in the workspace after a 404 |
| N19 | `9ff1099` | `69f24c0` | Registration emitted the inaccessible /api/auth/me Location |

After S15, all 15 authentication cases passed. After S16, all five workspace cases passed.
After the S17 pure refactor, all 98 backend tests, 26 frontend tests and 12 unchanged
desktop/mobile browser scenarios passed, along with build, lint and formatting checks.

## Final verification

- `dotnet format BallastLane.TaskManager.sln --no-restore --verify-no-changes`: passed.
- `dotnet test BallastLane.TaskManager.sln -c Release --no-restore`: **98 passed**.
- `npm test`: **26 passed**.
- `npm run build`, `npm run lint`, `npm run format:check`: passed.
- `npm run test:e2e`: **12 passed**, desktop and mobile, after all code changes.
- Browser-test backend build: zero warnings and errors.
- Browser runner stopped its servers and removed its isolated temporary database.
- Happy-path browser scenarios still permit no console errors or warnings.

Run frontend commands from `frontend`; follow the root README for the two-terminal demo.

## Deliberately deferred optional items

- **N23:** three explicit empty-Guid guards remain; their field-error behavior is tested.
- **N24:** OpenAPI's existing route-based security declarations remain; deriving them
  from endpoint metadata is a separate documentation enhancement.
- **N25:** PUT remains 204. Changing it to return a task would require a coordinated HTTP,
  client, test and documentation contract change.
- **N26:** defensive email normalization remains across layers.
- **N27:** shared validation-limit constants remain a separate cross-layer cleanup.
- Previously documented ordering tie-break, production hosting and deployment choices
  remain unchanged.

## Review 08 focus

Confirm valid email punctuation, the stale-delete UI behavior, unchanged validation responses,
preserved task field values after argument reordering, and registration without auto-login or
an inaccessible Location header. Inspect S17 and .NET formatting as separate commits.

The next step is independent Review 08 on this branch before merging into main.

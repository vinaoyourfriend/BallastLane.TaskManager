# Review 08: Review 07 fixes

- **Reviewer:** Claude Code (Opus 5.5)
- **Author:** Codex
- **Date:** 2026-11-28
- **Scope:** Branch `fix/review-07`, 11 commits (`6ed9564..83031f2`) on top of `main` at `fb2b3f6`. Codex's notes: [Review 07 fixes handoff](review-07-fixes-handoff.md).
- **Verification:**
  - **Backend:** `dotnet test -c Release`: **98/98 passed**. `dotnet format --verify-no-changes`: clean.
  - **Frontend:** `npm test`: **26/26 passed**. The build, lint and `npm run format:check` are all clean.
  - **Browser tests:** `npm run test:e2e`: **12/12 passed** (desktop + mobile). The runner removed its temporary database.
  - **Live probe:** I ran the Development API against a fresh scratch database and probed it with curl:

    | Probe | Result |
    | --- | --- |
    | Register `o'brien@example.com` | **201**, no `Location` header |
    | `GET /api/auth/session` right after registering | `{"authenticated":false}` (no auto-login) |
    | Register `O'Brien@Example.com` again | **409**, `application/problem+json`, `errors.email` |
    | Register with a weak password | **400**, `application/problem+json`, `errors.password` |
    | Sign in as the apostrophe user | 200 |
    | Create with `" T1 "`, InProgress, 2026-12-01 | 201, title trimmed, fields as sent |
    | Update to T2, Done, 2026-12-24, then read it back | 204, every field persisted in the right place |
    | Update with `status: "Nope"` / `dueDate: "0001-01-01"` | 400 with `errors.status` / `errors.title` |
    | Delete the task, then delete it again | 204, then 404 |

## Verdict

**Approved. Merge `fix/review-07` into `main`.** The commit history follows the order Review 07 asked for:
- S15, S16 and N19 each have a red commit, then a green one.
- S17 is one pure refactor commit (`e8b34b1`).
- `dotnet format` is its own style commit (`a808add`).

| Item | Status | Evidence |
| --- | --- | --- |
| S15 email punctuation | Fixed | `AllowedUserNameCharacters = string.Empty`. A theory test registers and signs in with both `o'brien` and `ana+tasks`. Live: 201. |
| S16 stale delete | Fixed | `useTasks.remove` treats only `ApiError` 404 as already gone, and anything else still reaches the dialog. The new test checks the row, the remaining row, the count and the notice. |
| S17 readability | Fixed | `Register` uses `ValidationProblems.Create`, and the live 400/409 responses keep the same problem shape and content type. `networkFailure` replaces the duplicated catch blocks. `Create` and `Update` now take their parameters in the same order. The unused `me` client method is gone. Counts are built from `statuses`. `AuthScreen` uses one copy object. |
| N19 Location | Fixed | 201 with no `Location`, covered by a test. |
| N20 health comment | Fixed | |
| N21 `dotnet format` | Fixed | `--verify-no-changes` is clean. |
| N22 seed dates | Documented | A comment explains the UTC seed date and the local overdue check. |
| N28 date formatter | Fixed | One formatter at module level, and `isOverdue` runs once per row. |
| N23–N27 | Deferred | Reasons are in the handoff. All were optional. |

The field reorder in S17 was the riskiest change. It's safe for two reasons. `DateOnly` and `TaskItemStatus` are different types, so a swapped argument wouldn't compile. And the live update round trip read every field back correctly.

## Nit (optional, don't let these delay the merge)

- **N29.** In `AccountService.cs` (lines 23–24), `dotnet format` moved the property pattern `{ SqliteErrorCode: 19, … }` to the same indentation as `catch`, so it now looks like a block. Putting the whole `when (…)` clause on one line, or extracting `private static bool IsUniqueViolation(DbUpdateException e)`, reads better and survives the formatter.
- **N30.** N14 is still open. When a title is missing, the DataAnnotations message reads "The Title field is required." while the domain messages read "Title is required and…". The UI validates first, so users rarely see it. It's one line per property: `[Required(ErrorMessage = "Title is required.")]`.

## Instructions for Codex

1. Merge `fix/review-07` into `main` and push.
2. N29 and N30 are optional. Do them only on a new short branch, after the merge, with the full suite run again.
3. No further code review is planned. What's left is the presentation and making the repository public before **Mon 2026-11-30, 15:30 BRT**.

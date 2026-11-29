# Review 09: Review 08 nits (N29, N30)

- **Reviewer:** Claude Code (Opus 5.5)
- **Author:** Codex
- **Date:** 2026-11-28
- **Scope:** Branch `fix/review-08-nits`, 4 commits (`d36a3e7..dbce07b`) on top of `main` at `9e3dce1`. Codex's notes: [Review 08 nits record](review-08-nits.md).
- **Verification:**
  - **Backend:** `dotnet test -c Release`: **103/103 passed**. `dotnet format --verify-no-changes`: clean.
  - **Frontend:** `npm test`: **26/26 passed**. The build, lint and `npm run format:check` are all clean.
  - **Browser tests:** `npm run test:e2e`: **12/12 passed** (desktop + mobile).

## Verdict

**Approved. Merge `fix/review-08-nits` into `main`.**

| Item | Status | Evidence |
| --- | --- | --- |
| N29 exception filter | Fixed | `catch (DbUpdateException error) when (IsUniqueViolation(error))` now reads as one clause. The SQLite codes (19 / 2067) are unchanged, and `dotnet format` leaves it alone. It's a pure refactor commit (`9e9555c`). |
| N30 required-field wording | Fixed | Explicit `ErrorMessage`s for title, status, due date, email and password. A new five-case theory (`d36a3e7`, red, then `c6ee797`, green) checks the status code, the `application/problem+json` content type, the single error key and the exact message for each missing field. |

The new test goes through the real HTTP pipeline (`ApiFactory` with SQLite), so a separate live probe would only repeat it.

The changes touch only attributes and one private helper. Field keys, status codes and validation rules are unchanged. All of the previous tests still pass, and five new ones were added (98 to 103).

## Nit

- **N31.** After the merge, item 1 under "Remaining work" in `docs/next-steps.md` ("Merge the completed N29/N30 branch into main") will be out of date. Remove it in the merge commit, or in a one-line docs commit.

## Instructions for Codex

1. Merge `fix/review-08-nits` into `main`, fix N31, and push.
2. The code review is closed. No further code changes are planned before submission (**Mon 2026-11-30, 15:30 BRT**). Any new change should come with a full suite run.

# Review 06: Review 05 fixes (final code review)

- **Reviewer:** Claude Code (Opus 5.5)
- **Author:** Codex
- **Date:** 2026-11-28
- **Scope:** Branch `fix/frontend-review-05`, 8 commits (`f71ff24..af47feb`) on top of `feature/frontend-workspace`. Codex's notes: [Review 05 fixes handoff](review-05-fixes-handoff.md).
- **Verification:**
  - **Backend:** `dotnet test -c Release`: **96/96 passed**.
  - **Frontend:** `npm ci`, then `npm test`: **25/25 passed**. The build, lint and `npm run format:check` are all clean.
  - **Browser tests:** `npm run test:e2e`: **12/12 passed** (desktop + mobile). The main demo-flow test now allows **no** console errors.
  - **Manual run:** in a fresh browser tab against a scratch database, I opened the app signed out, signed in as the demo user, created a task and signed out. **The console showed no warnings or errors.** Every API call succeeded:

    | Call | Status |
    | --- | --- |
    | `GET /api/auth/session` | 200 |
    | `GET /api/auth/csrf` | 200 |
    | `POST /api/auth/login` | 200 |
    | `GET /api/tasks` | 200 |
    | `POST /api/tasks` | 201 |
    | `POST /api/auth/logout` | 204 |

    The only `ERR_ABORTED` entries come from React StrictMode, which in development runs effects twice and cancels the first fetch. They don't log to the console and don't happen in a production build.
  - **Personal data:** `git grep` found no personal data or local paths in tracked files.

## Verdict

**Approved. The code review is complete.** Every finding from Reviews 01–05 is either fixed or deliberately deferred with a documented reason.

| Item | Status |
| --- | --- |
| M6 console 401 | Fixed. The public `GET /api/auth/session` always returns 200, and `GET /api/auth/me` stays protected as the example of an authorized endpoint. Done test-first: backend `SessionEndpointTests` → client test → e2e. |
| M6 test blind spot | Fixed. Expected console errors are now allowed per test through `@negative-400`, `@negative-401` and `@negative-503` tags, and the demo-flow test allows none. That fixes the root cause, not just the symptom. |
| S12 readability | Fixed. Prettier is configured, with `format` and `format:check` scripts. The `useTasks` hook and `TaskToolbar` component were extracted in a pure refactor commit (`a1f96b7`). |
| S13 structure | Fixed. `auth/validation.ts` exists, and the code reuses `statuses` and `statusLabels`. |
| S14 one-command demo | Not done, which is acceptable: the README starts with the two-terminal steps. |
| N6/N18 ordering tie-break | Deferred and documented. |

Two minor points aren't worth a delay:
- `Workspace.tsx` is still 242 lines, though after formatting most of it is JSX.
- Eight lines are over 100 characters, all of them long strings that Prettier won't break.

## Addendum: fresh-clone check of `main` (`b60ab51`)

I cloned `main` into an empty folder and followed the README exactly:
- `dotnet restore --locked-mode`, `dotnet tool restore` and `npm ci` all succeeded.
- `dotnet run --launch-profile http` and `npm run dev` both started.
- The app opened on port 5173 with a clean console.
- `/api/auth/session` returned 200 through the Vite proxy, and Scalar loaded.

Two small fixes came out of it:

- **F1. `scripts/demo.ps1` failed on Windows PowerShell 5.1.** `[Microsoft.PowerShell.Commands.WebRequestSession]::new()` throws `TypeNotFound`, because that type isn't loaded until a web cmdlet has run. The README said to use `pwsh`, but PowerShell 7 isn't installed on the demo machine. The fix: use `New-Object Microsoft.PowerShell.Commands.WebRequestSession` (the full demo passes with it under 5.1), and document `powershell -ExecutionPolicy Bypass -File scripts/demo.ps1` alongside `pwsh -File …`.
- **F2. The README intro was stale.** It said *"The frontend follow-up is ready for Review 06"*. Replace it with a final description of the app, and keep review-process wording out of the README; that history belongs in `docs/`.

**Status: both fixed in `331dc6c`.**
- I ran `powershell -ExecutionPolicy Bypass -File scripts/demo.ps1` under Windows PowerShell 5.1, and the full flow passed: login, list, create, read, update, delete and logout.
- The new README intro is accurate.
- The README links to this folder ("Review history").

## Before going public

1. ~~Merge `feature/frontend-workspace` and `fix/frontend-review-05` into `main`.~~ Done in `b60ab51`.
2. ~~Repeat the fresh-clone check on `main` after the merge.~~ Done; see the addendum above.
3. **Commit metadata.** Once the repository is public, GitHub shows every commit's author email. To keep a personal address private, rewrite the authors to your GitHub `noreply` address *before* making the repository public. This is the user's decision; the code doesn't depend on it.
4. **Presentation.** Cover the user story, the architecture (four .NET projects and React), the TDD history (red/green commits), a live demo, and the GenAI story from the "Concrete defect-to-test examples" section of `docs/genai.md`.

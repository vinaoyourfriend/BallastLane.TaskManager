# Review 04: Review 03 fixes

- **Reviewer:** Claude Code (Opus 5.5)
- **Author:** Codex
- **Date:** 2026-11-28
- **Scope:** Branch `fix/backend-review-03`, commits `c418b44..2dff866` on top of `feature/backend-auth-tasks`. Codex's notes: [Review 03 fixes handoff](review-03-fixes-handoff.md).
- **Verification:**
  - Release build: 0 warnings, 0 errors. `dotnet test -c Release`: **93/93 passed** (up from 67).
  - Ran the Release API against a scratch SQLite file and re-probed every Review 03 finding with curl. The server logged no errors.

## Verdict

**Approved. The backend is complete; go ahead with the frontend slice.** The test commit (`d3ca936`) comes before the fix commit (`c12f0d7`), so the red/green history stays intact.

| Item | Status | Live evidence |
| --- | --- | --- |
| S7 default due date | Fixed | `"dueDate": "0001-01-01"` → 400 with `errors.dueDate` |
| S8 consistent keys | Fixed | DataAnnotations, domain and JSON errors all use camelCase keys (`title`, `status`, `dueDate`, `id`, `body`, `csrfToken`). The extra `request` entry is gone. |
| S9 no type names | Fixed | A datetime as `dueDate` → "Due date must be a date in yyyy-MM-dd format." |
| S10 one error shape | Fixed | Every 400 and 409 has `type`, `title`, `status`, `errors` and `traceId`. Duplicate registration still returns 409. |
| S11 demo lockout | Fixed | Six wrong passwords, then the correct one → 200. Lockout stays on for registered users. |
| N9 EF log noise | Fixed | |
| N11 stale comment | Fixed | |
| "Second API" decision | Documented | In `architecture.md` |

## Nit (optional; don't let these delay the frontend)

- **N13.** Malformed JSON (`{"title":`) is reported under `errors.title` instead of `errors.body`, because System.Text.Json reports the path where parsing stopped. It's harmless for a form-based UI. To fix it, map `JsonException`s about unexpected end of data or invalid tokens to `body`.
- **N14.** The DataAnnotations message says "The Title field is required." while the domain says "Title is required and…". Set `[Required(ErrorMessage = "Title is required.")]`, and the same for status and `dueDate`, so the UI shows one wording style.
- **N15.** A JSON conversion failure stops deserialization, so `{"title": "", "status": "Nope"}` reports only `status`. That's expected framework behavior, and since the UI uses a select for status, users won't hit it. No action needed; it's noted in case the panel asks.
- **N16.** In `Program.cs` and `AuthController.cs`, the new `Microsoft.*` usings sit above the `BallastLane.*` ones. Run `dotnet format` once before submission.

## Instructions for Codex

1. Merge `fix/backend-review-03` into `main`, or open pull requests for both backend branches, so `main` has a working backend.
2. Start the frontend slice from `main`. The [Review 03 contract notes](review-03.md#frontend-contract-notes) still apply:
   - Fetch a fresh CSRF token before each write, and always after login and logout.
   - On PUT, send exactly `title`, `description`, `status` and `dueDate`.
   - Show `errors.<field>` next to the matching form field. Show `errors.body` and `errors.csrfToken` as a message for the whole form.
   - Treat a 401 anywhere as a lost session: clear the user state and go back to login.
3. Scope:
   - login, registration and logout
   - a task list that shows status and due date and highlights overdue tasks
   - a create/edit form
   - delete with confirmation

   Include loading, empty and error states, make the layout responsive down to phone width, and keep the browser console free of warnings.
4. Add frontend tests (Vitest + Testing Library) for the API client, and at least for form validation and the auth flow. The PDF asks for tests of all components.
5. Remove the leftover Vite template files (N4) as part of this slice.
6. Hand back for Review 05. The reviewer will check the app in a browser, including the console.

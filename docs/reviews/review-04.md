# Review 04: Review 03 fixes

**Reviewer:** Claude Code (Opus 5.5)
**Author:** Codex
**Scope:** Branch `fix/backend-review-03`, commits `c418b44..2dff866` on top of `feature/backend-auth-tasks`.
**Verification run by reviewer:**
- Release build: 0 warnings, 0 errors. `dotnet test -c Release`: **93/93 passed** (up from 67).
- Ran the Release API against a scratch SQLite file and re-probed every Review 03 finding with curl. The server logged no errors.

## Verdict

**Approved. The backend is done; go ahead with the frontend slice.** The test commit `d3ca936` comes before the fix commit `c12f0d7`, which keeps the red/green history intact.

| Item | Status | Live evidence |
| --- | --- | --- |
| S7 default due date | Fixed | `dueDate: "0001-01-01"` → 400 `errors.dueDate` |
| S8 consistent keys | Fixed | DataAnnotations, domain and JSON failures all use camelCase field keys (`title`, `status`, `dueDate`, `id`, `body`, `csrfToken`). The `request` noise entry is gone. |
| S9 no type-name leak | Fixed | A datetime as `dueDate` → "Due date must be a date in yyyy-MM-dd format." |
| S10 single shape | Fixed | Every 400/409 has `type`, `title`, `status`, `errors` and `traceId`. Duplicate registration keeps 409. |
| S11 demo lockout | Fixed | 6 wrong passwords, then the correct one → 200. Lockout stays on for registered users. |
| N9 EF log noise | Fixed | |
| N11 stale comment | Fixed | |
| "Second API" decision | Documented | `architecture.md` |

## Nit (optional; don't let these delay the frontend)

- **N13.** Malformed JSON (`{"title":`) is reported under `errors.title` instead of `errors.body`, because System.Text.Json reports the path where parsing stopped. It's harmless for a form-based UI. If you fix it, map `JsonException`s whose message mentions an unexpected end of data or invalid tokens to `body`.
- **N14.** The DataAnnotations message reads "The Title field is required." while the domain says "Title is required and…". Set `[Required(ErrorMessage = "Title is required.")]` (same for status and dueDate) so the UI shows one wording style.
- **N15.** A JSON conversion failure stops deserialization, so `{"title":"","status":"Nope"}` reports only `status`. That's expected framework behavior. The UI uses a select for status, so users won't hit it. No action needed; it's listed here in case the panel asks.
- **N16.** `Program.cs` and `AuthController.cs` have the new `Microsoft.*` usings above `BallastLane.*`. Run `dotnet format` once before submission.

## Instructions for Codex

1. Merge `fix/backend-review-03` into `main` (or open PRs for both branches into `main`), so `main` has a working backend.
2. Start the frontend slice from `main`. Follow the "Frontend contract notes" in `review-03.md`, which still apply:
   - Fetch a fresh CSRF token before each write. Always refetch after login and logout.
   - On PUT, send exactly `title`, `description`, `status` and `dueDate`.
   - Map `errors.<field>` to the form fields. Show `errors.body` and `errors.csrfToken` as a form-level message.
   - A 401 anywhere means the session is gone: clear user state and route to login.
3. Scope: login, register, logout, task list (status and due date visible, overdue highlighted), create/edit form, and delete with confirmation. Include loading, empty and error states, and make it responsive down to mobile width. No browser console warnings.
4. Add frontend tests for the API client and at least the form validation and auth flow (Vitest + Testing Library). The PDF asks for tests of "all components".
5. Remove the leftover Vite template assets (N4) as part of this slice.
6. Hand back for **Review 05**. I'll check it in a browser, including the console.

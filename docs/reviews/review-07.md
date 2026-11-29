# Review 07: Whole-codebase audit before submission

- **Reviewer:** Claude Code (Opus 5.5)
- **Author:** Codex
- **Date:** 2026-11-28
- **Scope:** Every file in `src/` and `frontend/src` (`c66258e..9c0cb80`), as one change. Reviews 03–06 each looked at one slice; this pass reads the whole application at once.
- **Method:** Four review passes:
  1. **Security review:** authentication, authorization, CSRF, cookies, injection, over-posting, data exposure.
  2. **Correctness review:** line-by-line, plus cross-file call sites.
  3. **Cleanup review:** four parallel angles (reuse, simplification, efficiency, altitude).
  4. **Live probe:** Development API against a scratch SQLite database, driven with curl.

## Verdict

**Still approved. Nothing blocks submission.** One real bug (S15) is worth a small test-first fix. The other items make the code easier to screen-share. If time is short, do S15, S16, N20 and N21 and skip the rest.

## Security review: no exploitable findings

Nothing reached the reporting bar of confidence 8/10 or higher. These properties were checked and are correct:

- **Ownership:** every task query filters by the user id from the auth claim. A task owned by someone else returns 404.
- **CSRF:** the antiforgery filter is global, so it also covers anonymous `register` and `login`. It skips only safe methods, and nothing uses `[IgnoreAntiforgeryToken]`. No CORS is configured, so another site can't read `/api/auth/csrf`.
- **Cookies:** HttpOnly, SameSite=Strict, Secure outside Development, a fixed one-hour lifetime, and 401/403 instead of a redirect. Logout rotates the security stamp with a validation interval of 0.
- **Over-posting:** the request DTOs have no `id` or `userId`, `UnmappedMemberHandling.Disallow` rejects unknown members, and the entity setters are private.
- **Injection:** all data access is EF Core LINQ, with no raw SQL and no file or process sinks.
- **Error exposure:** messages from formatter exceptions are suppressed, and no developer exception page is wired up.
- **Frontend:** no `dangerouslySetInnerHTML`, nothing stored in `localStorage`, and ids are URL-encoded.
- **Demo account:** it exists only in Development. The seeder, migrations, OpenAPI and Scalar are all inside `IsDevelopment()`.

Two items scored below the bar and are recorded in case the panel asks:
- **Duplicate-email 409:** a duplicate registration returns 409 "This email is already registered.", which reveals whether an account exists. This is a deliberate UX tradeoff. Login returns the same 401 for every failure.
- **Login timing:** login skips password hashing for unknown emails. The 409 already reveals the same information.

---

## Should

### S15. Some valid email addresses can't register *(verified live)*
`RegisterAsync` uses the email as the Identity `UserName`. Identity's default `AllowedUserNameCharacters` allows only letters, digits and `-._@+`. So an address like `o'brien@example.com` passes `[EmailAddress]` and the frontend check, then fails in `CreateAsync`:

    POST /api/auth/register {"email":"o'brien@example.com", ...}
    → 400  errors.email: "Username 'o'brien@example.com' is invalid, can only contain letters or digits."

The message also talks about a "Username", which the UI never shows.

**Fix test-first:**
1. Add an API test that registers an address with an apostrophe and expects 201.
2. In `Infrastructure/DependencyInjection.cs`, set `options.User.AllowedUserNameCharacters = string.Empty`. That turns off the character check, so the email rules come only from `[EmailAddress]` and `RequireUniqueEmail`.

`ana+tasks@example.com` already works (201) and should keep working.

### S16. Deleting an already-deleted task leaves a row that can't be removed
If a task was deleted in another tab, `DELETE` returns 404. The dialog then shows "This task could not be found. Refresh your task list." and the row stays.

**Fix:** in `useTasks.remove`, treat `ApiError` 404 as success and remove the row locally, since what the user wanted has already happened. Add a Vitest case for it.

### S17. Readability cleanups (one pure refactor commit, no behavior change)
The panel will read these files on screen. Each item below was found by more than one cleanup angle:

- **`AuthController.Register` (lines 44–49):** it rebuilds the errors-to-ModelState loop by hand. Call `ValidationProblems.Create(HttpContext, result.Errors, status)` instead; it already takes a status code.
- **`frontend/src/api/client.ts`:** the AbortError check and the `ApiError(0, 'Unable to reach the server…')` block appear twice (lines 77–86 and 94–103). Extract one `networkFailure(error): never` helper.
- **`CreateTaskRequest(Title, Description, DueDate, Status)` and `UpdateTaskRequest(Title, Description, Status, DueDate)`:** they carry the same four fields with the last two swapped, and so do `TaskItem.Create` and `TaskItem.Update`. Use one parameter order everywhere, or one shared `TaskInput` record.
- **`ApiClient.me`:** it's dead code. Nothing in the app calls it, only a test stub. Remove it from the client type and the stub, and keep the protected `/api/auth/me` endpoint on the server.
- **`Workspace.tsx` counts (lines 62–67):** they list each status by hand, while `TaskToolbar` iterates `statuses`. Build them from `statuses`, so adding a status can't leave a count missing.
- **`AuthScreen.tsx` submit label (lines 183–189):** it's a two-level nested ternary, and `registering ? … : …` repeats about eight times. Use one `copy` object chosen by mode.

## Nit

- **N19.** A successful registration returns 201 with `Location: /api/auth/me`, but registration doesn't sign the user in, so that URL returns 401. Return 201 without a `Location`.
- **N20.** The `HealthController.cs:10` comment still says readiness is "pending the persistence/authentication slice". Reword it as a deliberate liveness-only choice.
- **N21.** N16 from Review 04 is still open: the `using` order is mixed in `AuthController.cs` and `Program.cs`. Run `dotnet format` once, as its own commit.
- **N22.** The seeder computes "today" in UTC, but the UI decides overdue by the browser's local date. From 21:00 BRT onward, the seeded dates shift by one day. Use local time or add a comment. This doesn't affect a 15:30 demo.
- **N23.** The `Guid.Empty` check is copied into three actions. A parameter attribute such as `[Required(DisallowAllDefaultValues = true)]` would send it through the same model-state pipeline as every other 400.
- **N24.** `ApiDocumentTransformer` (lines 36–38) decides which operations need auth from a hand-kept list of paths. Read `[Authorize]`/`[AllowAnonymous]` from endpoint metadata instead, so a new controller can't be documented wrongly.
- **N25.** `PUT` returns 204, so the client rebuilds the saved row and depends on mirroring the server's trimming. Returning 200 with `TaskResponse`, as `POST` does, makes the server the source of truth.
- **N26.** The email is trimmed in five places. Keep the trim in the DTO `init` and in `client.ts` `credentials()`, and drop the others.
- **N27.** The limits are bare numbers repeated in every layer: 200 and 2000 for title and description, 254, 128 and 8 for email and password. Use one named constant per stack, for example `TaskItem.TitleMaxLength` used by `AppDbContext`.
- **N28.** `formatDueDate` builds a new `Intl.DateTimeFormat` for every row on every render, and `isOverdue` runs twice per row. Hoist the formatter to module level.

## Considered and rejected

- **Dropping the `FindByEmailAsync` pre-check in `RegisterAsync`.** Keep it. It makes a duplicate email (409) take priority over weak-password errors (400), and it skips PBKDF2 hashing for duplicates.
- **Delete as one SQL `ExecuteDeleteAsync`, and memoizing filters or counts in `Workspace`.** Not worth it at this scale: SQLite runs in-process and lists hold tens of rows.
- **Fetching a CSRF token before every write, and the zero stamp-validation interval.** Both are documented tradeoffs.

## Instructions for Codex

1. Branch `fix/review-07` from `main`.
2. Fix **S15** test-first (red commit, then green), then **S16** the same way.
3. Make **S17** a single pure-refactor commit. The existing 96 backend tests, 25 Vitest tests and 12 Playwright scenarios must still pass unchanged, except for removing the `me` stub.
4. Nits: **N20** and **N21** are quick, so do them. Do the rest only if time allows. N25 changes the API contract, so update `client.ts`, its tests and the README together, or skip it.
5. Run the full suite plus `npm run format:check`, and hand back for Review 08. Deadline: **Mon 2026-11-30, 15:30 BRT**. Don't start anything after Sunday evening that can't be finished and verified.

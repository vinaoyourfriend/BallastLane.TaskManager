# Review 03: Backend slice (auth + tasks CRUD)

**Reviewer:** Claude Code (Opus 5.5)
**Author:** Codex
**Scope:** Branch `feature/backend-auth-tasks`, commits `c0226e0..36be277` (9 commits) on top of `87c2d07`.
**Verification run by reviewer:**
- `dotnet restore --locked-mode`: OK. Release build: 0 warnings. `dotnet test -c Release`: **67/67 passed**.
- Ran the Release API against a scratch SQLite file and probed it with curl. Covered: demo login (mixed-case email with trailing space), lowercase enum, empty/`null` body, whitespace title, `Guid.Empty`, `id`/`userId` in the body, a datetime sent as `dueDate`, a CSRF token that went stale after login, logout, lockout, OpenAPI and Scalar. The server logged no errors.

## Verdict

**Approved, with the Should items below to fix in a short follow-up before the frontend slice.** Nothing here blocks merging into `main`.

This is strong work, and the panel will see that:
- Red/green commit pairs give real TDD evidence in the history.
- All Review 01 Must items are fixed and covered by tests (M2 domain exception, M3 required nullable DTO fields, M4 `ApiFactory` with in-memory SQLite plus migrations, M5 response DTOs).
- Ownership comes only from claims. Missing and foreign-owned tasks both return 404. `UnmappedMemberHandling.Disallow` blocks over-posting (`userId` in the body returns 400), and there's a test for it.
- The cookie setup is done right: HttpOnly, SameSite=Strict, a 401/403 instead of a 302, and antiforgery on every write including login. Logout rotates the security stamp and a test proves the old cookie stops working.
- The handoff note and README document the tradeoffs honestly: logout signs out all sessions, the seed recreates sample tasks if all are deleted, and five failed logins lock the account.

---

## Should

### S7. The domain still accepts `0001-01-01` as a due date
M3 fixed the *omitted* case. But `POST {"dueDate":"0001-01-01", ...}` returns **201** (verified live), and `default(DateOnly)` is exactly the sentinel M3 was about. Add a domain rule, e.g. `dueDate == default` → `errors["dueDate"]`. A sane range such as year ≥ 2000 would also work; record that as a local decision in `architecture.md`. Write the domain test first.

### S8. Validation error keys are inconsistent, which will hurt the frontend
The same 400 response shape uses three key styles, depending on which layer rejected the request:

| Source | Example key |
| --- | --- |
| DataAnnotations | `"Title"` (PascalCase) |
| Domain exception | `"title"` (camelCase) |
| JSON deserialization | `"$.dueDate"`, plus a noise entry `"request": ["The request field is required."]` |

The React form needs to map errors to fields with one rule. Fix:
- `options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider())` in `AddControllers` makes ModelState keys use JSON (camelCase) names.
- Suppress the implicit-required `request` entry, either with `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes` or by making the action parameter nullable (`TaskWriteRequest? request`).
- Add an API test asserting that the keys are exactly `title` / `description` / `status` / `dueDate` for each failure source.

### S9. JSON errors leak .NET type names
Sending a datetime as `dueDate` returns *"The JSON value could not be converted to System.Nullable`1[System.DateOnly]…"*. Set `JsonOptions.AllowInputFormatterExceptionMessages = false` (in `AddJsonOptions`) to get a generic message, or map it to "dueDate must be a date in yyyy-MM-dd format." It's a small information leak, and the user can't act on the message anyway.

### S10. Make all 400 responses one ProblemDetails shape
Framework 400s include `type` and `traceId`. `DomainValidationExceptionHandler` and `TasksController.InvalidId()` build their own `ValidationProblemDetails` without them. Use `IProblemDetailsService` or `ProblemDetailsFactory` in the handler, and `ValidationProblem(...)` in the controller, so every 400 has the same fields.

### S11. Demo account lockout is a live-demo risk
Five wrong passwords lock `demo@ballastlane.test` for 15 minutes. That's verified live and documented in the README. If someone on the panel mistypes during the call, the demo stops. Keep lockout for registered users, but in Development have the seeder either set `LockoutEnabled = false` for the demo user or reset `AccessFailedCount`/`LockoutEnd` on startup. Document which one you chose.

## Nit

- **N3, N4, N6** are still deferred, and that's fine. N6 (`CreatedAt`, ordering by creation) will matter for the frontend list. Consider doing it alongside S7, since both are domain + migration changes.
- **N9.** EF Core logs every SQL statement at Information in Development, which makes the console noisy during the demo. Add `"Microsoft.EntityFrameworkCore.Database.Command": "Warning"` in `appsettings.Development.json`.
- **N10.** The connection string `Data Source=ballastlane.db` resolves against the working directory. The README documents this, but running from the repo root and from Visual Studio gives you two different databases. Consider resolving it against `ContentRootPath`.
- **N11.** `CreateTask.cs` still has the comment *"The future HTTP adapter must supply userId…"*. The adapter exists now, so update or remove the comment.
- **N12.** `docs/reviews/review-02.md` quoted the personal path it flagged. The reviewer has already removed it; Codex doesn't need to do anything.

---

## Frontend contract notes (for the next slice)

These are not defects; the frontend needs to handle them.
- **Refresh the CSRF token after login and logout.** A token fetched before login is rejected with 400 after login (verified). The simplest client approach: fetch `/api/auth/csrf` right before each write, or after every identity change.
- **Send only the four fields on PUT.** `id` or any unknown property returns 400 because of `UnmappedMemberHandling.Disallow`.
- Status values are strings (`ToDo`/`InProgress`/`Done`), and `dueDate` is `yyyy-MM-dd`.
- A 401 on any request means the session is gone (it expired or the user signed out elsewhere). Route to login.

## Instructions for Codex

1. On a new branch from `feature/backend-auth-tasks` (or on top of it): fix **S7–S11** and **N9, N11**, test-first where behavior changes (S7, S8, S10, S11). Optionally do N6 together with S7.
2. Keep the red/green commit style.
3. Then start the frontend slice: login/register/logout, task list, create/edit form with field errors from S8, and delete with confirmation. Follow the contract notes above. Use the real API through the Vite proxy, and make sure the browser console has no warnings.
4. Hand back for **Review 04** after the backend fixes, or after the frontend slice if you do both. Say which.

## Decision: "second API"
The user decided (2026-11-28) to keep **one host with separate `AuthController` and `TasksController`**. No separate ASP.NET project. Codex: make sure `docs/architecture.md` states this as a decision, not an open question. In one or two sentences, explain that the auth API and the tasks API are separate route groups, controllers and DTOs, sharing one composition root and one database.

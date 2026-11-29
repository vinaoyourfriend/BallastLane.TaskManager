# Review 03: Backend slice (auth + task CRUD)

- **Reviewer:** Claude Code (Opus 5.5)
- **Author:** Codex
- **Date:** 2026-11-28
- **Scope:** Branch `feature/backend-auth-tasks`, 9 commits (`d5f281b..e9eab9a`) on top of `c66258e`. Codex's notes: [backend slice handoff](backend-slice-handoff.md).
- **Verification:**
  - `dotnet restore --locked-mode`: OK. Release build: 0 warnings. `dotnet test -c Release`: **67/67 passed**.
  - Ran the Release API against a scratch SQLite file and probed it with curl. The probes covered:
    - demo login with a mixed-case email and a trailing space
    - a lowercase status value
    - an empty body and a `null` body
    - a whitespace-only title
    - `Guid.Empty` as the task id
    - `id` and `userId` in the request body
    - a datetime sent as `dueDate`
    - a CSRF token that went stale after login
    - logout and lockout
    - OpenAPI and Scalar

    The server logged no errors.

## Verdict

**Approved.** Fix the Should items below in a short follow-up before the frontend slice. Nothing here blocks merging into `main`.

This is strong work, and the panel will see that:
- **TDD evidence.** Red/green commit pairs show it in the history.
- **Review 01 Musts.** All of them are fixed and covered by tests:
  - M2: a domain validation exception
  - M3: required nullable DTO fields
  - M4: `ApiFactory` with in-memory SQLite and migrations
  - M5: response DTOs
- **Ownership.** The user id comes only from the auth claims. A missing task and another user's task both return 404.
- **Over-posting.** `UnmappedMemberHandling.Disallow` makes a body with `userId` return 400, and a test covers it.
- **Cookie setup.** It's done right: `HttpOnly`, `SameSite=Strict`, 401/403 instead of a redirect, and antiforgery on every write, including login. Logout rotates the security stamp, and a test proves the old cookie stops working.
- **Documented tradeoffs.** The handoff and README are honest about them:
  - logout signs out every session of that user
  - the seed recreates the sample tasks if all of them are deleted
  - five failed logins lock an account

---

## Should

### S7. The domain still accepts `0001-01-01` as a due date
M3 fixed the *omitted* case, but `POST {"dueDate": "0001-01-01", ...}` still returns **201** (verified live), and `default(DateOnly)` is exactly the placeholder value M3 was about. Add a domain rule, such as `dueDate == default` → `errors["dueDate"]`. A minimum year such as 2000 would also work; record the choice in `architecture.md`. Write the domain test first.

### S8. Validation error keys are inconsistent
The same 400 response shape uses three key styles, depending on which layer rejected the request:

| Source | Example key |
| --- | --- |
| DataAnnotations | `"Title"` (PascalCase) |
| Domain exception | `"title"` (camelCase) |
| JSON deserialization | `"$.dueDate"`, plus an extra `"request": ["The request field is required."]` |

The React form needs one rule for mapping errors to fields. To fix it:
- Add `options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider())` in `AddControllers`, so ModelState keys use the JSON (camelCase) names.
- Remove the implicit `request` entry, either with `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes` or by making the action parameter nullable (`TaskWriteRequest? request`).
- Add an API test asserting that the keys are exactly `title`, `description`, `status` and `dueDate` for every failure source.

### S9. JSON errors leak .NET type names
Sending a datetime as `dueDate` returns *"The JSON value could not be converted to System.Nullable`1[System.DateOnly]…"*. That's a small information leak, and the user can't act on the message anyway. Set `JsonOptions.AllowInputFormatterExceptionMessages = false` (in `AddJsonOptions`), or map the error to "dueDate must be a date in yyyy-MM-dd format."

### S10. Give every 400 response the same ProblemDetails shape
The framework's 400 responses include `type` and `traceId`. `DomainValidationExceptionHandler` and `TasksController.InvalidId()` build their own `ValidationProblemDetails` without them. Use `IProblemDetailsService` or `ProblemDetailsFactory` in the handler and `ValidationProblem(...)` in the controller, so every 400 has the same fields.

### S11. Demo-account lockout is a live-demo risk
Five wrong passwords lock `demo@ballastlane.test` for 15 minutes. This was verified live and is documented in the README. If someone on the panel mistypes during the call, the demo stops. Keep lockout for registered users, but in Development have the seeder either set `LockoutEnabled = false` for the demo user or reset `AccessFailedCount` and `LockoutEnd` on startup. Document which one you chose.

## Nit

- **N3, N4 and N6** are still deferred, and that's fine. N6 (`CreatedAt`, creation order) will matter for the frontend list; consider doing it together with S7, since both are domain and migration changes.
- **N9.** In Development, EF Core logs every SQL statement at Information level, which makes the console noisy during the demo. Add `"Microsoft.EntityFrameworkCore.Database.Command": "Warning"` to `appsettings.Development.json`.
- **N10.** The connection string `Data Source=ballastlane.db` resolves against the working directory. The README documents this, but running from the repo root and from Visual Studio creates two different databases. Consider resolving it against `ContentRootPath`.
- **N11.** `CreateTask.cs` still says *"The future HTTP adapter must supply userId…"*. The adapter exists now; update or remove the comment.
- **N12.** `review-02.md` quoted the personal path it flagged. The reviewer has already removed it; Codex doesn't need to do anything.

---

## Frontend contract notes

These aren't defects; they're behaviors the frontend must handle.
- **Fetch a new CSRF token after login and logout.** A token fetched before login is rejected with 400 after login (verified). The simplest approach is to fetch `/api/auth/csrf` right before each write.
- **Send only the four task fields on PUT.** `id` or any other unknown property returns 400, because of `UnmappedMemberHandling.Disallow`.
- **Use the API's formats.** Status values are strings (`ToDo`, `InProgress`, `Done`), and `dueDate` is `yyyy-MM-dd`.
- **Treat a 401 on any request as a lost session.** It means the session expired or the user signed out elsewhere. Go back to the login screen.

## Decision: "second API"

On 2026-11-28 the user chose **one host with separate `AuthController` and `TasksController`**, not a separate ASP.NET project. Codex: record this in `docs/architecture.md` as a decision rather than an open question. Explain in a sentence or two that the auth API and the task API have separate routes, controllers and DTOs, and share one composition root and one database.

## Instructions for Codex

1. Fix S7–S11, N9 and N11 on a branch based on `feature/backend-auth-tasks`. Write the tests first wherever behavior changes (S7, S8, S10, S11). Optionally do N6 together with S7.
2. Keep the red/green commit style.
3. Then start the frontend slice:
   - login, registration and logout
   - the task list
   - a create/edit form that shows the S8 field errors
   - delete with confirmation

   Follow the contract notes above, use the real API through the Vite proxy, and keep the browser console free of warnings.
4. Hand back for Review 04 after the backend fixes, or after the frontend slice if you do both. Say which.

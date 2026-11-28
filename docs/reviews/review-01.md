# Review 01: Initial scaffold

- **Reviewer:** Claude Code (Opus 5.5)
- **Author:** Codex
- **Date:** 2026-11-28
- **Scope:** The whole repository before Git was initialized: solution layout, Domain `TaskItem`, Application `CreateTask`, Infrastructure `AppDbContext`/`TaskRepository`, the health endpoint, the React shell and the docs.
- **Verification:** `dotnet test`: 15/15 passed. `npm run build`: OK. `npm run lint`: clean.

## Summary

The base is solid:
- The layers depend in the right direction.
- The domain is protected with private setters, a factory and validate-before-mutate.
- Persistence tests use real SQLite with foreign keys enabled, not the EF InMemory provider.
- There are already tests that one user can't reach another user's tasks.

The findings below should be fixed before or during the next slice (auth + task CRUD), while they are still cheap to change.

**Severity:** **Must** blocks the next slice or affects how the panel judges the work · **Should** is a clear improvement · **Nit** is optional. Finding numbers (M1, S1, N1…) continue across all reviews.

---

## Must

### M1. Write all repository docs in English
`README.md` and everything in `docs/` are in Portuguese. The exercise, the panel and the presentation are all in English, and the panel will screen-share the repository. Translate the existing docs, and write all future docs, comments and commit messages in English.

### M2. Use a dedicated domain exception for validation, not `ArgumentException`
`TaskItem` reports business-rule violations with `ArgumentException`, `ArgumentNullException` and `ArgumentOutOfRangeException`. The API would then have to map *every* `ArgumentException` to 400. Genuine bugs, such as framework misuse or a bad `Guid` parse inside our own code, would also come back as 400 instead of 500.
- Add `BallastLane.Domain.Common.DomainValidationException`, or a `Result`/`ValidationError` type if you prefer. It should carry field-level errors (`IDictionary<string, string[]>`).
- Map it to `ValidationProblemDetails` (400) in one place: an `IExceptionHandler` in the Api project.
- Keep `ArgumentException` for real programming errors only. `userId == Guid.Empty` counts as one, because a client never supplies the user id.
- Update `TaskItemTests` first (red), then the implementation (green).

### M3. An omitted `dueDate` silently becomes `0001-01-01`
Suppose a controller binds `CreateTaskRequest(string Title, string Description, DateOnly DueDate)` directly. A JSON body without `dueDate` then deserializes to `default(DateOnly)` and passes domain validation, because past dates are allowed.
- The HTTP request DTO must use `DateOnly?` with `[Required]` or explicit validation. Status needs the same check.
- Keep HTTP DTOs in the Api project, separate from Application commands.
- Add an API test: *POST without `dueDate` → 400*.

### M4. Tests must not touch the real application database
`HealthEndpointTests` uses a bare `WebApplicationFactory<Program>`. Once the auth slice runs migrations and the seed at startup, this test will create and seed `ballastlane.db` on disk. Add a shared `ApiFactory : WebApplicationFactory<Program>` now:
- Replace `AppDbContext` with a SQLite in-memory connection that stays open for the factory's lifetime.
- Use the `Testing` environment, and skip the Development seed unless a test asks for it.
- Make it the base for every API test: auth, tasks and health.

### M5. Never return domain entities from controllers
`CreateTask.ExecuteAsync` returns `TaskItem`. That's fine inside Application, but the controller must map it to a response DTO (`TaskResponse`). Serializing the entity exposes `UserId` and couples the API contract to the domain shape. This is a classic pitfall in AI-generated code, so mention it in the GenAI write-up.

## Should

### S1. Move infrastructure wiring out of `Program.cs`
`Program.cs` imports `Microsoft.EntityFrameworkCore` and calls `UseSqlite` directly. Add `services.AddInfrastructure(configuration)` in the Infrastructure project, and `AddApplication()` for the use cases. `Program.cs` then only composes the app, which also makes the Clean Architecture boundaries easier for the panel to see.

### S2. Use one unit-of-work rule in the repository
`AddAsync` needs an explicit `SaveChangesAsync`, but `DeleteAsync` saves internally. Pick one approach: explicit `SaveChangesAsync` everywhere (preferred, because then use cases control the transaction), or self-saving methods everywhere.

Updates also work only through EF change tracking (`GetAsync` → mutate → `SaveChangesAsync`), which leaks EF behavior into Application. Add an explicit `Update(TaskItem)`, or at least document the contract on `ITaskRepository`.

### S3. Complete the use cases before the controller
Add `ListTasks`, `GetTask`, `UpdateTask` and `DeleteTask`, test-first, each with an owner-scoped repository call. Return the same not-found result for a missing task *and* for a task owned by another user, so the API never reveals that someone else's task exists. Plain handler classes are enough; don't add a mediator.

### S4. Add OpenAPI for the demo
It isn't required, but it makes the live demo much stronger. Use `AddOpenApi()` + `MapOpenApi()` (built into .NET 10) plus a UI such as Scalar or Swagger UI, in Development only. Show the auth scheme, so the panel can see which endpoints are public and which are protected.

### S5. Settle the auth and CSRF design before writing code
The proposal (ASP.NET Core Identity, cookie auth, a same-origin SPA) is a good, defensible choice. It must ship with:
- `SameSite=Strict` (or `Lax`), `HttpOnly`, and an explicit `SecurePolicy`.
- An antiforgery strategy for state-changing requests: a custom header plus `SameSite`, or ASP.NET antiforgery tokens.
- Cookie events that return **401/403 instead of a 302 redirect** to a login page (`OnRedirectToLogin` / `OnRedirectToAccessDenied`). This is the most common bug in this setup, so cover it with a test.
- Endpoints that match the documented contract: `register` 201 / 400 / 409, `login` 200 / 401, `logout` 204, `me` 200 / 401.

If you choose JWT instead, document why. Either way, explain the choice in two sentences in the README.

### S6. Keep the "second API" clearly separate
Two route groups in one host is a reasonable reading of "a second API". Make the separation visible anyway: separate `AuthController` and `TasksController`, their own DTOs, and a section in the architecture doc. Whether to build an actual second ASP.NET project is an open question for the user (see the end of this review).

## Nit

- **N1.** Rename `WorkItemStatus` to `TaskItemStatus` to match `TaskItem`. (`TaskStatus` would clash with `System.Threading.Tasks.TaskStatus`.)
- **N2.** The title is trimmed but the description isn't. Trim both or neither, and decide whether a `null` description becomes `""` at the HTTP boundary.
- **N3.** The `.csproj` files repeat `Nullable`, `ImplicitUsings` and `TargetFramework`, which `Directory.Build.props` could hold once.
- **N4.** Remove the leftover Vite template files if they're unused: `src/assets/hero.png`, `react.svg`, `vite.svg`, `public/icons.svg` and the template `frontend/README.md`.
- **N5.** The README hard-codes a test count ("15 tests"), which will go stale. Point to the `dotnet test` output instead.
- **N6.** `TaskRepository.ListAsync` orders by `DueDate` then `Id`, and ordering by `Guid` is effectively random. Add `CreatedAt` (and `UpdatedAt`) to the entity and use creation order; the timestamps also help the UI.

---

## Instructions for Codex

1. Fix M1–M5, S1, S2 and N1 first. Follow red → green → refactor, in small changes.
2. Then implement auth (S5) and task CRUD (S3), with API tests built on the `ApiFactory` from M4. Cover:
   - 401 for an anonymous request on every `/api/tasks` route.
   - 404 when user B touches user A's task.
   - 400 for a missing title, a title over 200 characters, a missing `dueDate`, an invalid status string and a malformed id.
   - 201 with `Location` on create, and 204 on update and delete.
3. Add an EF migration and an idempotent Development seed with one demo user and a few tasks. Document the credentials in the README.
4. Stop after the backend slice and hand back for review before starting the frontend.

## Open questions for the user

- Should a Git repository be initialized now? Small commits per red/green step give the panel visible TDD evidence and make review diffs much easier.
- "Second API": is one host with separate auth and task controllers enough, or should auth be a separate ASP.NET project?

> **Resolved later:** Git was initialized after Review 02. The user chose one host with separate controllers (recorded in Review 03).

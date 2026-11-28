# Review 01: Initial scaffold

**Reviewer:** Claude Code (Opus 5.5)
**Author:** Codex
**Scope:** Everything in the repo as of 2026-11-28. That covers the solution layout, Domain `TaskItem`, Application `CreateTask`, Infrastructure `AppDbContext`/`TaskRepository`, the health endpoint, the React shell and the docs.
**Verification run by reviewer:** `dotnet test`: 15/15 passed. `npm run build`: OK. `npm run lint`: clean.

Overall: the base is solid. The layering is correct and the domain is protected (private setters, a factory and validate-before-mutate). Codex chose real SQLite with foreign keys enabled over the EF InMemory provider. The isolation tests across users are a good start. The findings below should be fixed **before or during** the next slice (auth + tasks CRUD). Fixing them later will be harder.

Severity: **[Must]** blocks the next slice or affects how the panel judges us · **[Should]** clear improvement · **[Nit]** optional.

---

## Must

### M1. Write all repository docs in English
`README.md` and everything in `docs/` are in Portuguese. The exercise, the panel and the presentation are in English, and the panel will screen-share the repo. Translate the existing docs and write all future docs, comments and commit messages in English.

### M2. Use a dedicated domain exception for validation, not `ArgumentException`
`TaskItem` reports business-rule violations with `ArgumentException`, `ArgumentNullException` and `ArgumentOutOfRangeException`. The API would then have to map *every* `ArgumentException` to 400. Genuine bugs, such as framework misuse or a bad Guid parse inside our own code, would also come back as 400 instead of 500.
- Add `BallastLane.Domain.Common.DomainValidationException`, or a `Result`/`ValidationError` type if you prefer. It should carry field-level errors (`IDictionary<string,string[]>`).
- Map it to `ValidationProblemDetails` (400) in one place, an `IExceptionHandler` in the Api project.
- Keep a guard exception (`ArgumentException`) for real programming errors only. `userId == Guid.Empty` counts as one, because a client never supplies it.
- Update `TaskItemTests` first (red), then the implementation (green).

### M3. An omitted `dueDate` in HTTP silently becomes `0001-01-01`
`CreateTaskRequest(string Title, string Description, DateOnly DueDate)`: if a controller binds this record directly, a JSON body without `dueDate` deserializes to `default(DateOnly)` and passes domain validation, because past dates are allowed. The HTTP request DTO must use `DateOnly?` with `[Required]` (or explicit validation), and `TaskStatus` needs an equivalent check. Keep HTTP DTOs in the Api project, separate from Application commands. Add an API test: *POST without dueDate → 400*.

### M4. Tests must not touch the real app database
`HealthEndpointTests` uses a bare `WebApplicationFactory<Program>`. In the auth slice, migrations and the seed will run at startup, and this test will then create and seed `ballastlane.db` on disk. Add a shared `ApiFactory : WebApplicationFactory<Program>` now:
- Replace `AppDbContext` with a SQLite in-memory connection that stays open for the factory's lifetime.
- Use environment `Testing`, and skip the dev seed unless a test asks for it.
- Make it the base for every API test (auth, tasks, health).

### M5. Never return domain entities from controllers
`CreateTask.ExecuteAsync` returns `TaskItem`. That's fine inside Application, but the controller must map it to a response DTO (`TaskResponse`). Serializing the entity exposes `UserId` and couples the API contract to the domain shape. Mention this in the GenAI write-up; it's a classic AI-generated-code pitfall.

## Should

### S1. Move infrastructure wiring out of `Program.cs`
`Program.cs` imports `Microsoft.EntityFrameworkCore` and calls `UseSqlite` directly. Add `services.AddInfrastructure(configuration)` in the Infrastructure project, plus an `AddApplication()` for the use cases. `Program.cs` then only composes. This also helps the panel see the Clean Architecture boundaries.

### S2. Use one Unit-of-Work semantic in the repository
`AddAsync` + `SaveChangesAsync` are explicit, but `DeleteAsync` saves internally. Pick one approach: explicit `SaveChangesAsync` everywhere (preferred, because use cases control the transaction), or self-saving methods everywhere. Also, updating currently works only through EF change tracking (`GetAsync` → mutate → `SaveChangesAsync`). That leaks EF semantics into Application. Add an explicit `Update(TaskItem)`, or at least document the contract on `ITaskRepository`.

### S3. Complete the use-case set before the controller
Add `ListTasks`, `GetTask`, `UpdateTask` and `DeleteTask`, test-first and each with an owner-scoped repository call. Return a `NotFound` outcome for missing tasks *and* tasks owned by another user, so the API never reveals that another user's task exists. Don't add a mediator; plain handler classes are fine.

### S4. Add OpenAPI for the demo
Not required, but it makes the live demo much stronger. Use `AddOpenApi()` + `MapOpenApi()` (built into .NET 10), plus a UI (Scalar or Swagger UI) in Development only. Show the auth scheme so the panel can see public vs. protected endpoints.

### S5. Auth design: settle the CSRF approach before writing code
The cookie + Identity + same-origin SPA proposal is a good, defensible choice. It must ship with:
- `SameSite=Strict` (or Lax) + HttpOnly + `SecurePolicy` set
- an antiforgery strategy for state-changing requests (a custom header plus `SameSite`, or ASP.NET antiforgery tokens)
- API cookie events that return **401/403, not 302 redirects** to a login page (`OnRedirectToLogin` / `OnRedirectToAccessDenied`). This is the most common bug in this setup. Cover it with a test.
- Endpoints that match the doc: `register` 201 / 400 / 409, `login` 200 / 401, `logout` 204, `me` 200 / 401.

If you choose JWT instead, document why. Either way, the README must explain the choice in two sentences.

### S6. "A second API": keep it a clear separation
Two route groups in one host is a reasonable reading. Make the separation visible anyway: a separate `AuthController`/`UsersController`, their own DTOs, and a section in the architecture doc. (Open question for the user: do they want an actual second ASP.NET project? See the end of this file.)

## Nit

- **N1.** `WorkItemStatus` sits next to `TaskItem`. Rename it to `TaskItemStatus` for consistency; `TaskStatus` would clash with `System.Threading.Tasks.TaskStatus`.
- **N2.** The title is trimmed but the description is not. Trim both or neither, and decide whether `null` description → `""` at the HTTP boundary.
- **N3.** The csprojs repeat `Nullable`/`ImplicitUsings`/`TargetFramework`, which `Directory.Build.props` can hold.
- **N4.** Remove leftover Vite template files (`src/assets/hero.png`, `react.svg`, `vite.svg`, `public/icons.svg`, template `frontend/README.md`) if they're unused.
- **N5.** The README hard-codes test counts ("15 tests") that will go stale. Point to `dotnet test` output instead.
- **N6.** `TaskRepository.ListAsync` orders by `DueDate` then `Id`. Ordering by Guid is effectively random. Use creation order: add `CreatedAt` (and `UpdatedAt`) to the entity, which also helps the UI.

---

## Instructions for Codex (next slice)

1. Fix M1–M5, S1, S2 and N1 first. Follow red → green → refactor and keep each change small.
2. Then implement **auth** (S5) and **tasks CRUD** (S3) with API tests built on the `ApiFactory` from M4. Cover:
   - 401 anonymous on every `/api/tasks` route
   - 404 when user B touches user A's task
   - 400 for: missing title, title > 200, missing dueDate, invalid status string, malformed id
   - 201 + `Location` on create, 204 on update/delete
3. Add an EF migration and an idempotent Development seed with one demo user plus some tasks. Document the credentials in the README.
4. Stop after the backend slice and hand back for **Review 02** before starting the frontend CRUD.

## Open questions for the user
- Should a git repo be initialized now? Small commits per red/green step give the panel visible TDD evidence and make review diffs much easier.
- "Second API": is one host with separate auth/task controllers enough, or should it be a separate ASP.NET project?

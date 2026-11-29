# Architecture and decisions

## Dependencies

- Domain: standard library, entity, enum, and field-level DomainValidationException.
- Application -> Domain: task use cases, repository contract, and account service port.
- Infrastructure -> Application -> Domain: persistence, Identity, seed, and dependency registration.
- Api -> Application and Infrastructure: HTTP adapters and composition.
- React -> API over HTTP.

AddApplication registers use cases. AddInfrastructure configures SQLite, Identity, repositories,
and account services. Program composes these and HTTP concerns without configuring EF directly.
Tests share one project with folders per layer; there is no mediator or generic repository.

## Local choices, not PDF requirements

1. .NET 10 and packages 10.0.12 match the installed runtime.
2. MVC ControllerBase/AddControllers provide Web API; React provides UI.
   The PDF does not prescribe Razor or the older ASP.NET MVC 5.
3. SQLite simplifies setup while allowing relational tests, including foreign keys.
4. Tasks reuse the GenAI scenario. Id/UserId are Guid; DueDate is DateOnly.
   HTTP camelCase dueDate represents the PDF's due_date field.
5. TaskItemStatus values: ToDo, InProgress, Done. Title and description are trimmed.
   Title is required, maximum 200 characters; description allows empty, maximum 2000.
   HTTP omitted/null description becomes empty; domain callers must supply a non-null string.
6. DueDate is required at the HTTP boundary using nullable DateOnly plus Required.
   Past dates represent overdue tasks. Missing, malformed, or null dates return 400.
   The domain also rejects default(DateOnly), 0001-01-01, as an uninitialized sentinel.
   This is a local validation decision, not a PDF requirement or a general ban on old dates.
   Status is required and serialized as a string; integer enum input is rejected.
7. Ownership comes only from authenticated claims. Unknown JSON members, including userId,
   are rejected. Controllers map entities to TaskResponse, which omits ownership information.
8. Decision confirmed by the user: keep one host with separate authentication and task APIs.
   AuthController and TasksController use separate route groups and DTOs, sharing one
   composition root and one database; no separate ASP.NET project is needed.
9. Ordering remains due date then ID for deterministic ties. Creation/update timestamps and
   creation-order tie-breaking are deferred review nits, not exercise requirements.

## Authentication and antiforgery

Application exposes IAccountService; Infrastructure adapts UserManager and SignInManager.
Identity stores salted password hashes, normalized unique usernames/emails, security stamps,
and lockout state. The normalized username equals email, so its unique index also protects
concurrent registration. Expected unique-constraint failures map to duplicate email;
other database failures remain server errors.

The SPA uses an HttpOnly SameSite=Strict cookie to avoid JavaScript token storage.
Cookies require Secure outside Development. Login is nonpersistent, expires after one hour,
and does not slide. HTTPS redirection/HSTS run outside Development/Testing.
Development permits local HTTP; production needs configured HTTPS and durable data-protection keys.

GET /api/auth/csrf issues the antiforgery cookie and returns requestToken. A global MVC
authorization filter validates X-CSRF-TOKEN on unsafe requests, including login/registration.
Authorization middleware runs first, so anonymous task requests return 401.
Tokens are bound to the identity and must be refreshed after login/logout.
No permissive CORS policy is enabled; Vite proxies /api during development.

Cookie events return 401/403 without redirects. Logout rotates the security stamp, invalidating
all sessions; immediate stamp checks cost a database lookup per authenticated request.
Five failed password attempts lock registered accounts for 15 minutes. The Development seeder
sets LockoutEnabled=false only on its demo account, including an existing locked demo account;
normal registrations retain lockout. Demo task edits and passwords are preserved.
Passwords need at least eight characters, uppercase/lowercase letters, a digit, and a non-alphanumeric character.
Account recovery, email verification, and MFA are outside this exercise slice.

## Validation and transactions

DomainValidationException carries field errors; only it maps to 400 ValidationProblemDetails.
ArgumentException remains a programming guard (for example, empty internal owner ID).
HTTP DTOs are separate from Application commands and validate missing values explicitly.
Entities validate all input before mutation.

SystemTextJsonValidationMetadataProvider uses JSON property names for required-field errors.
The invalid ModelState response factory normalizes JSON paths to camelCase field keys and
maps root/empty-body errors to body. Implicit non-nullable parameter validation is suppressed,
while explicit Required attributes and body-binding checks remain active. This removes the
redundant request error without permitting a missing request body.
Input formatter exception messages are disabled; deserialization exceptions receive safe,
field-specific messages. Internal type names and parser positions are not returned.

MVC ProblemDetailsFactory supplies type, title, status, errors, and traceId consistently for
model binding, domain validation, ID guards, password validation, and antiforgery failures.
Controllers use ValidationProblem; the domain handler and antiforgery filter use the shared
factory helper. Non-field keys are body, csrfToken, and id. Duplicate registration uses the
same factory with status 409. Development SQL command logging is reduced to Warning.

Repository AddAsync/Update/Remove stage mutations. Write use cases explicitly call SaveChangesAsync,
owning the commit boundary. GetAsync scopes by ID and owner; absent and not-owned tasks both
produce not-found. Application explicitly stages updates without depending on EF tracking behavior.

If a task is deleted between load and save, TaskRepository translates DbUpdateConcurrencyException
only when its entry list is nonempty and every entry is a TaskItem in Modified or Deleted state.
The Application-owned TaskNoLongerExistsException retains the original as InnerException; its
contract is documented on ITaskRepository.SaveChangesAsync. UpdateTask and DeleteTask catch
only this exception around the save and return false, which the existing controllers map to 404.
Unrelated save failures still propagate, and creation is unchanged. There are no retries or
concurrency tokens: zero affected rows means the task is gone, while simultaneous edits remain
last-write-wins.

## Persistence and initialization

AppDbContext maps Tasks and Identity with Task.UserId -> AppUser.Id and foreign keys enabled.
SQLite does not enforce HasMaxLength text limits; domain validation remains necessary.
InitialCreate and the model snapshot are checked in; dotnet-ef is pinned in the tool manifest.

Only Development automatically migrates and seeds one demo user and three tasks.
The seed preserves edits and adds samples only if the demo user has no tasks; it does not reset
an existing account password. Other environments require explicit migrations.
Testing replaces context/options registrations with isolated SQLite, applies real migrations,
and uses ephemeral data-protection keys. Demo data is skipped unless explicitly requested.

The file lifecycle test migrates repeatedly, closes/reopens its own temporary database,
checks persistence, and deletes only its temporary files.

## Frontend

App owns in-memory session state and checks public /api/auth/session at startup. It returns 200
for both anonymous and authenticated states, and is never cached; /api/auth/me remains protected.
AuthScreen handles account forms. useTasks owns loading, refresh, creation, update, deletion,
phase, and load errors. TaskToolbar owns the filter/search controls; Workspace composes these
with dialog and notification state. Account access and workspace are
state-driven screens without deep links or a routing dependency.
The typed API client handles transport/response guards, fresh antiforgery tokens, protected 401s,
canonical field errors, and interrupted network responses. It does not cache tokens or persist
authentication material in browser storage. Invalid login credentials correctly return 401;
normal anonymous startup no longer produces an error response. Protected 401s clear the task
workspace immediately.

Task forms whitelist exactly title/description/status/dueDate, normalize strings like Domain,
retain input on failure, and focus the first invalid field. Date-only formatting avoids timezone
shifts, and overdue comparisons use the local day. Search and status filters operate locally on
the API's unpaginated list. Updates use normalized input following a successful 204 response.

Native dialogs provide an inert background; explicit focus management handles initial focus,
Tab wrapping, Escape, opener restoration, and backdrop-only dismissal. Busy writes prevent closing.
System fonts, CSS, and small code-native icons avoid external asset/font requests.
Unused Vite assets and the obsolete frontend health-check client have been removed.

Vitest/Testing Library cover transport, auth flow, validation/forms, task state, dates, and dialogs.
The Playwright runner builds the unchanged backend, starts isolated local servers and a temporary
SQLite file, runs desktop/mobile flows through the real Vite proxy, then removes its own database.
It uses a fresh headless browser context, never the user's normal browser profile.
Clean happy-path browser tests fail every console warning/error with no allowlist. Expected HTTP
messages are permitted only for specifically tagged, explicitly named negative tests: invalid
registration (400), wrong password/expired session (401), and an injected service failure (503).
Frontend formatting is enforced with Prettier; credential validation lives in auth, while task
validation, options, and toolbar reuse the shared status definitions.

## API reference

The root README contains the implemented route/status table.
Development exposes /openapi/v1.json and /scalar/v1. The document marks session requirements
on protected routes and antiforgery on writes, with 201/204 mutation responses.
Documentation routes are absent outside Development. Scalar's optional AI agent is disabled.

## Official references

- [MVC Web API](https://learn.microsoft.com/en-us/aspnet/core/web-api/?view=aspnetcore-10.0)
- [SQLite](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/)
- [Antiforgery](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0)
- [Error handling](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0)
- [Migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying)
- [OpenAPI customization](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0)
- [Scalar integration](https://scalar.com/products/api-references/integrations/aspnetcore/integration)

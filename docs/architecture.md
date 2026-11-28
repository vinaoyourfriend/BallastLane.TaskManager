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
   Status is required and serialized as a string; integer enum input is rejected.
7. Ownership comes only from authenticated claims. Unknown JSON members, including userId,
   are rejected. Controllers map entities to TaskResponse, which omits ownership information.
8. Two logical APIs share one host: AuthController and TasksController have separate routes,
   DTOs, and responsibilities. "A second API" does not explicitly require separate processes.
   If the panel expects separate deployments, that interpretation remains to confirm.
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
Five failed password attempts lock the account for 15 minutes. Passwords need at least eight
characters, uppercase/lowercase letters, a digit, and a non-alphanumeric character.
Account recovery, email verification, and MFA are outside this exercise slice.

## Validation and transactions

DomainValidationException carries field errors; only it maps to 400 ValidationProblemDetails.
ArgumentException remains a programming guard (for example, empty internal owner ID).
HTTP DTOs are separate from Application commands and validate missing values explicitly.
Entities validate all input before mutation.

Repository AddAsync/Update/Remove stage mutations. Write use cases explicitly call SaveChangesAsync,
owning the commit boundary. GetAsync scopes by ID and owner; absent and not-owned tasks both
produce not-found. Application explicitly stages updates without depending on EF tracking behavior.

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

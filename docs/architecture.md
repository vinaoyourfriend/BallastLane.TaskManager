# Architecture and decisions

## Dependencies

- Domain: standard library only.
- Application -> Domain: use case and repository contract.
- Infrastructure -> Application -> Domain: EF, SQLite, and Identity model.
- Api -> Application and Infrastructure: HTTP adapter and dependency composition.
- React -> API over HTTP.

The API references Infrastructure to register implementations; business rules do not depend on it.
Tests share one project with folders for each layer. No mediator or microservices are introduced.

## Local choices, not PDF requirements

1. .NET 10 and packages at 10.0.12 match the installed environment.
2. ControllerBase/AddControllers use the MVC infrastructure for Web API; React provides the UI.
   The PDF does not prescribe Razor or the older ASP.NET MVC 5.
3. React/TypeScript/Vite and SQLite simplify setup and real relational database tests.
4. Task management reuses the GenAI scenario. Id/UserId are Guid and DueDate is DateOnly.
5. Status values: ToDo, InProgress, Done. Title is required, trimmed, and limited to 200 characters.
   Description allows an empty string, up to 2000 characters, but not null.
   These limits and status values are local decisions.
6. Past dates are allowed to represent overdue tasks. Missing/invalid dates still need HTTP
   validation. DateOnly does not represent a time or time zone.
7. Users will access only their own tasks. Repository queries filter by owner; the HTTP adapter
   will obtain UserId from claims. The creation DTO does not contain UserId.
8. Identity is the chosen direction for users/passwords; it is not registered in the pipeline yet.
   The proposal is an HttpOnly cookie with the SPA on the same origin. CSRF protection, HTTPS,
   and logout belong to the authentication implementation, which is pending.
9. Two logical API groups in one host: /api/auth and /api/tasks. The phrase "a second API"
   does not clarify whether two services/processes are required. Confirm this interpretation
   before submission if separate services are expected.

## Proposed HTTP contract

Only the first route is implemented.

| Method | Route | Purpose / responses |
| --- | --- | --- |
| GET | /api/health | Implemented: public 200; liveness without a database check |
| POST | /api/auth/register | Register: 201, 400 invalid input, 409 duplicate |
| POST | /api/auth/login | Login: 200, 401 invalid credentials |
| POST | /api/auth/logout | Logout: 204 |
| GET | /api/auth/me | Current user: 200, 401 without a session |
| GET | /api/tasks | List owned tasks: 200, 401 without a session |
| GET | /api/tasks/{id} | Read: 200, 404 missing/not owned, 401 without a session |
| POST | /api/tasks | Create: 201 with Location, 400 invalid input, 401 without a session |
| PUT | /api/tasks/{id} | Update: 204, 400 invalid input, 404 missing/not owned, 401 without a session |
| DELETE | /api/tasks/{id} | Delete: 204, 404 missing/not owned, 401 without a session |

Translate validation failures into ProblemDetails/ValidationProblemDetails without exposing exceptions.
There are no public task endpoints or simulated authentication in this scaffold.

## Persistence

AppDbContext maps Tasks and Identity, with a foreign key from Task.UserId to AppUser.Id.
SQLite does not enforce the text limits configured by HasMaxLength; domain validation is necessary.
In-memory SQLite tests keep foreign keys enabled; they do not use the EF InMemory provider.
EnsureCreated is used only in tests. The final application will use migrations and an idempotent
Development seed. The application database, migrations, credentials, and authentication are pending.

Official references consulted:

- [MVC Web API](https://learn.microsoft.com/en-us/aspnet/core/web-api/?view=aspnetcore-10.0)
- [SQLite](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/)
- [Identity for SPAs](https://learn.microsoft.com/en-gb/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0)
- [Vite](https://vite.dev/guide/)

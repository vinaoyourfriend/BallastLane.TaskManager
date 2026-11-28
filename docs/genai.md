# Initial GenAI record

Tool: Codex. The user requested a full reading of the PDF and an initial scaffold under source/repos,
without Git. All project content must be in English.
The user subsequently authorized Git initialization and connection to the supplied GitHub repository.
The prompt below was prepared from the exercise for reuse. It is not a literal transcript
of internal commands or a claim that the complete exercise has been delivered.

## Proposed prompt

> Create an initial C#/.NET task management REST API scaffold and React/TypeScript UI.
> Use ASP.NET Core MVC controllers, Clean Architecture and SQLite with separate users/tasks.
> Tasks have ID, title, description, status, due_date and associated user.
> Keep Domain independent of EF/ASP.NET; define repository ports in Application and
> implementations in Infrastructure. Plan public/protected routes and Identity registration/login.
> Do not accept owner IDs from client JSON: the HTTP adapter must use authenticated claims.
> Start with failing domain tests, implement passing behavior and review it. Test real SQLite
> foreign keys and cross-user isolation. Prepare a responsive shell and README.
> Write all code, comments, UI text, messages, tests and documentation in English.
> Document assumptions separately from requirements. Do not claim CRUD/login/demo credentials
> exist before they work. Do not initialize Git. Use C:/Users/vinic/source/repos/BallastLane.TaskManager.

## Representative output

- src/BallastLane.Domain/Tasks/TaskItem.cs: entity, creation, updates, and validation.
- src/BallastLane.Application/Tasks/CreateTask.cs: use case independent of HTTP/EF.
- src/BallastLane.Infrastructure/Persistence/TaskRepository.cs: queries by ID/owner.
- tests/BallastLane.Tests/Infrastructure/TaskRepositoryTests.cs: real CRUD and isolation.

Implemented excerpt:

    public Task<TaskItem?> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
        => database.Tasks.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);

This filter establishes isolation only when UserId comes from an authenticated session.
Task endpoints do not exist yet; HTTP authorization has not been verified at this stage.

## Validation and review

- The entire PDF was extracted, and all three pages were rendered/inspected.
- The matrix separates requirements from local stack, field, and status choices.
- Nine domain tests ran against unimplemented methods: all failed.
  After implementation, the 15-test suite passed with no skipped tests.
- Real SQLite: reads after clearing tracking, updates, deletion, required foreign key,
  and blocked reads/listing/deletion for another owner.
- Health tested through WebApplicationFactory; the React client validates responses at runtime.
- Frontend build/lint and a proxy smoke test were included in the initial verification.
- Packages match the runtime; lockfiles record dependencies.

## Corrections and limitations

- Creation DTO omits UserId; the HTTP adapter will obtain the owner from claims.
- Validation before mutation prevents partial entity updates on failure.
- Past dates are allowed; rejecting them would invent an unspecified rule.
- An Identity model does not mean login is implemented.
- Health tests do not establish coverage for future CRUD/authentication endpoints.
- The "second API" ambiguity is documented without assuming mandatory microservices.
- Authentication/CSRF, HTTP date validation, migrations/seed, final UI, authentication/
  authorization tests, and presentation are pending. Update this record as they are implemented.

# Ballast Lane - Task Manager

Initial scaffold prepared after reading all three pages of the V6 technical exercise.
This is a runnable foundation; the complete exercise is still in development.
Repository: [BallastLane.TaskManager](https://github.com/vinaoyourfriend/BallastLane.TaskManager).

All project content must be written in English, including code, comments, documentation,
UI text, validation messages, test names, and presentation materials.

## Stack and structure

- .NET 10 / C#, ASP.NET Core Web API with MVC controllers.
- EF Core / SQLite, with a user model prepared for ASP.NET Core Identity.
- React 19, TypeScript, and Vite 8.
- xUnit, WebApplicationFactory, and real SQLite for persistence tests.

    src/
      BallastLane.Domain/          Entity and validation rules
      BallastLane.Application/     CreateTask use case and ITaskRepository contract
      BallastLane.Infrastructure/  EF Core, SQLite, and Identity model
      BallastLane.Api/             Dependency composition and public health controller
    frontend/                     React and HTTP client
    tests/BallastLane.Tests/       Domain, Application, Infrastructure, and API tests
    docs/                         Requirements, architecture, next steps, and GenAI record

## Proposed user story

> As a registered user, I want to create, view, edit and delete my tasks, including a title,
> description, status and due date, so that I can organize my work.

Task management is a domain choice aligned with the GenAI example, rather than a requirement
for the main CRUD application.

## Running the application

Verified environment: .NET SDK 10.0.401, runtime 10.0.12, Node.js 24.19.0, and npm 11.17.0.
global.json selects the available SDK. Microsoft packages are pinned to 10.0.12, with lockfiles.
Docker and a database server are not required.

From the project root:

    dotnet restore --locked-mode
    dotnet test BallastLane.TaskManager.sln
    dotnet run --project src/BallastLane.Api --launch-profile http

API: http://127.0.0.1:5080. The only implemented endpoint is GET /api/health.
It verifies that the process responds; it does not check the database or authentication.

In another terminal:

    cd frontend
    npm ci
    npm run dev

Open http://127.0.0.1:5173. The page calls the API through the Vite proxy.
If you started the API after opening the page, reload the page.

Frontend checks:

    npm run build
    npm run lint

The /api proxy is provided by the development server. Production hosting is pending;
npm run preview does not provide the API on its own.

## Implemented

- Task entity with creation, updates, validation, and identity preservation.
- CreateTask use case independent of HTTP and EF.
- Repository supporting creation, reads, updates through tracked entities, and deletion by owner.
- Task/user mappings with a foreign key, tested against real SQLite.
- Health endpoint and initial React/API communication.
- 15 passing tests: domain (9), application (2), persistence (3), and HTTP (1).
- Initial domain TDD cycle: 9 failing tests before implementation, then passing tests.

## Pending

Registration/login, authentication configuration, task endpoints, CRUD screens, migrations,
the application database, seed data, and demo credentials. A mapped AppUser does not mean
login is implemented. The database file will be created after migrations are introduced;
tests use temporary databases. No demo credentials are available at this stage.

See [requirements](docs/requirements.md), [architecture](docs/architecture.md),
[next steps](docs/next-steps.md), and the [GenAI record](docs/genai.md).

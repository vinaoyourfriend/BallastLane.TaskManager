# Ballast Lane - Task Manager

A task management application with registration, cookie-based login, and a task API scoped to
the signed-in user. Tasks include a title, description, status, and due date.

The backend and React workspace are implemented. The frontend follow-up is ready for Review 06,
including account access, task CRUD, status/search filters, and responsive layouts.

## Quick start

Prerequisites: .NET SDK 10.0.401 (selected by global.json). Node.js 24 was verified for the frontend.
Microsoft packages are pinned to 10.0.12. No database server or Docker is required.

Use two terminals from the solution root.

Terminal 1 - backend:

    dotnet restore --locked-mode
    dotnet tool restore
    dotnet run --project src/BallastLane.Api --launch-profile http

Terminal 2 - frontend:

    cd frontend
    npm ci
    npm run dev

Open http://127.0.0.1:5173 and use the demo credentials below.
The API listens on http://127.0.0.1:5080. No global Node packages are required.

The Development profile serves http://127.0.0.1:5080, applies the SQLite migration, and creates
the demo account and three sample tasks. Repeated startup preserves existing tasks and edits.
If all demo tasks are deleted, the next Development startup recreates the samples.
The database file is relative to the API working directory and is ignored by Git.

## Demo credentials

- Email: demo@ballastlane.test
- Password: DemoPassword123!

This account is seeded only in Development. Registration does not sign the new user in automatically.
Passwords require at least eight characters, uppercase and lowercase letters, a digit, and a
non-alphanumeric character. Emails are unique without regard to case. Five failed login
attempts lock registered accounts for 15 minutes. The seeded Development demo account has
lockout disabled so typing mistakes cannot interrupt the demonstration. Startup also disables
lockout for an existing demo account; registered users keep the normal policy.

With the API running, exercise login, list/create/read/update/delete, and logout:

    pwsh -File scripts/demo.ps1

The script removes its temporary task and leaves the seeded tasks intact.

## API and authentication

Development API reference: http://127.0.0.1:5080/scalar/v1
OpenAPI document: http://127.0.0.1:5080/openapi/v1.json

Identity uses an HttpOnly, SameSite=Strict session cookie so a same-origin SPA does not need
to store a bearer token in JavaScript. Every write, including registration and login, requires
an ASP.NET antiforgery token in X-CSRF-TOKEN to protect cookie-authenticated requests against CSRF.

For a client that keeps cookies between requests:

1. GET /api/auth/csrf and read requestToken.
2. Send that value in X-CSRF-TOKEN on POST, PUT, or DELETE.
3. Fetch a fresh token after login/logout; it is bound to the current identity.
   The demo script fetches one before every write.

Sessions expire after one hour without sliding renewal. Logout changes the security stamp,
invalidating all existing sessions for that user. Each authenticated request checks the stamp,
trading a database lookup for immediate invalidation. API failures return 401/403 without redirects.
Cookies use Secure outside Development; local Development supports plain HTTP.

| Method | Route | Behavior |
| --- | --- | --- |
| GET | /api/health | Public liveness, 200; does not query storage |
| GET | /api/auth/session | Public, uncached 200 session state for startup; no anonymous 401 |
| GET | /api/auth/csrf | Public antiforgery token |
| POST | /api/auth/register | 201 user, 400 validation, 409 duplicate email |
| POST | /api/auth/login | 200 user/session cookie, 401 invalid credentials or lockout |
| POST | /api/auth/logout | 204; session and antiforgery token required |
| GET | /api/auth/me | 200 current user, 401 without session |
| GET | /api/tasks | 200 owned tasks |
| GET | /api/tasks/{id} | 200 task, 404 missing/not owned |
| POST | /api/tasks | 201 task with Location, 400 validation |
| PUT | /api/tasks/{id} | 204, 400 validation, 404 missing/not owned |
| DELETE | /api/tasks/{id} | 204, 400 invalid ID, 404 missing/not owned |

All task routes require a session. Writes also require the antiforgery token.
A write accepts title, description, status (ToDo, InProgress, Done), and dueDate (YYYY-MM-DD).
Title, status, and dueDate are required. Description omitted/null becomes an empty string.
Unknown fields, including userId, are rejected. Task responses omit the owner ID.
Validation failures return application/problem+json with type, title, status, errors, and traceId.
Task field keys are consistently title, description, status, and dueDate across required-field,
business-rule, and JSON-format errors. There are no JSON-path prefixes or request-parameter noise.
Non-field errors use body for invalid/empty JSON, csrfToken for antiforgery failures, or id for
route identifiers. JSON errors use safe messages without internal .NET type names.
Malformed IDs return 400. The default date 0001-01-01 is rejected; other past dates remain valid.

OpenAPI describes cookie and antiforgery requirements. In Scalar, fetch the token and configure
the CsrfToken header before a write; refresh it after login. Browser requests send same-origin
cookies automatically. The demo script provides a repeatable walkthrough.

The startup session check uses public /api/auth/session, which returns authenticated=false or
an authenticated user with HTTP 200. The separate /api/auth/me endpoint stays protected.

## Frontend workspace

With the backend running, open another terminal:

    cd frontend
    npm ci
    npm run dev

Open http://127.0.0.1:5173 and sign in with the demo credentials, or register a new account.
Registration returns to sign-in without automatically opening a session.
Vite proxies /api to the backend; no cross-origin cookie configuration is needed.

The workspace supports task creation, editing, deletion with confirmation, status/search filters,
and overdue-date highlighting. Failed writes preserve input and show field/form errors.
A lost session clears the workspace and returns to sign-in. Layouts support mobile widths.

    npm test
    npm run build
    npm run lint
    npm run format:check
    npm run test:e2e

Vitest/Testing Library cover client, forms, account flows, and task state. The browser command
starts its own API/Vite servers with a temporary database, runs desktop/mobile Playwright tests,
and cleans up. Windows uses installed headless Microsoft Edge. Other platforms need Playwright
Chromium installed; see frontend/README.md for browser and port overrides.
Browser screenshots/traces are under frontend/test-results and ignored by Git.

The Vite development proxy is not production hosting. Same-origin production integration and
deployment remain a final checkpoint after review.

## Architecture and verification

- Domain: entity and business validation; standard library only.
- Application: task use cases, account port, and repository contract.
- Infrastructure: EF/SQLite, Identity, migration, Development seed, and dependency registration.
- Api: MVC controllers, HTTP DTOs, antiforgery filter, exception mapping, and composition.

Repository mutations stage changes; use cases explicitly commit through SaveChangesAsync.
API tests run in Testing with isolated SQLite, real migrations, and ephemeral data-protection keys.
They never initialize or seed the application database. A dedicated test explicitly enables
Development against its isolated database to verify startup and documentation.

    dotnet test BallastLane.TaskManager.sln --configuration Release

Use test output for the current count. Coverage includes CRUD, cross-user isolation, validation,
cookies/CSRF, logout revocation, lockout, migration persistence, and seed idempotence.
Commits retain failing tests followed by passing implementations as TDD evidence.

Outside Development, apply migrations explicitly before running the API:

    dotnet ef database update --project src/BallastLane.Infrastructure --startup-project src/BallastLane.Api

Production does not auto-migrate or seed and requires HTTPS. Deployment, durable data-protection
key storage, and frontend hosting are outside this slice.

## User story and review

> As a registered user, I want to create, view, edit and delete my tasks, including a title,
> description, status and due date, so that I can organize my work.

Task management aligns with the GenAI example; it is a domain choice for the main CRUD application.
All project content and future presentation materials must be in English.

See [requirements](docs/requirements.md), [architecture](docs/architecture.md),
[next steps](docs/next-steps.md), [GenAI record](docs/genai.md), and the
[backend handoff](docs/reviews/backend-slice-handoff.md) and
[frontend Review 05 handoff](docs/reviews/frontend-slice-handoff.md) and
[Review 06 handoff](docs/reviews/review-05-fixes-handoff.md).

# V6 exercise requirements

Source read in full: Net - BLA - Technical Interview Exercise - V6.pdf (3 pages).

| Page | Requirement | Current status |
| --- | --- | --- |
| 1 | C#/.NET, ASP.NET MVC, Web API, and storage | MVC controllers, .NET 10, and SQLite implemented |
| 1 | Clean Architecture and independent components | Four projects; business rules independent of EF/HTTP |
| 1 | Informal user story included in presentation | User story documented; presentation deck ready, not yet delivered |
| 1 | CRUD API with appropriate verbs, parameters, and responses | Owner-scoped endpoints implemented/tested |
| 1 | Create a user, log in, and persist user information | Identity registration/login and persisted accounts |
| 1 | Application data storage and separate user storage | Tasks and Identity tables with migration |
| 1 | Unique ID and at least two other fields | Tasks have title/description/status/due date/owner; users have ID/email/username and Identity fields |
| 1 | Second API for registration/login and public/protected endpoints | User-confirmed single host with separate auth/task controllers, DTOs, and route groups |
| 1 | Data access layer supporting CRUD | Implemented with explicit use-case commit boundaries |
| 1 | Independent business logic and validation | Domain/Application separated; field errors mapped in API |
| 1 | Tests for data, business logic, and endpoints | Backend unit/integration, frontend Vitest/Testing Library, and real API browser tests |
| 1 and 3 | TDD in development, preferred in evaluation | Red/green commits for backend, frontend client/forms, and regression fixes |
| 1 and 2 | Responsive, user-friendly frontend framework | Account/task screens implemented; desktop/mobile browser checks pass |
| 2 | Frontend CRUD and organized components/state | Implemented with separate client, forms, task components, and session state |
| 2 | README with setup instructions | Updated for backend/frontend, demo credentials, and automated checks |
| 2 | Seeded demo data and credentials | Development account and three tasks; credentials tested/documented |
| 2 | GenAI task API: title, description, status, due_date, and user | Implemented; HTTP dueDate represents due_date |
| 2 | Prompt/output/validation/corrections/edge cases/auth | genai.md records prompts, examples, TDD, and corrections |
| 2 | Present story/choices/architecture/demo over Meet/Zoom with GitHub or IDE | Presentation deck and demo walkthrough ready; presentation not yet delivered |
| 3 | Quality, readability, sufficient coverage, correct functionality | Backend/frontend checks pass; independent frontend review and fresh-clone setup check completed |
| 3 | Optional/desirable: no browser console warnings | Happy-path console strictly clean; expected HTTP errors scoped to named negative tests |
| 3 | GenAI fluency and critical evaluation | Prompt/review record maintained; deck ready, presentation not yet delivered |

## Not specified

The PDF does not prescribe a .NET version, database, test library, frontend framework,
authentication mechanism, main CRUD domain, hosting platform, Docker, administrator role, or CI/CD.
It specifies no deadline, time limit, or numerical coverage minimum.
These choices must not be presented as Ballast Lane requirements.

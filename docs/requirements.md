# V6 exercise requirements

Source read in full: Net - BLA - Technical Interview Exercise - V6.pdf (3 pages).

| Page | Requirement | Current status |
| --- | --- | --- |
| 1 | C#/.NET, ASP.NET MVC, Web API, and storage | MVC controllers, .NET 10, and SQLite implemented |
| 1 | Clean Architecture and independent components | Four projects; business rules independent of EF/HTTP |
| 1 | Informal user story included in presentation | README story prepared; presentation pending |
| 1 | CRUD API with appropriate verbs, parameters, and responses | Owner-scoped endpoints implemented/tested |
| 1 | Create a user, log in, and persist user information | Identity registration/login and persisted accounts |
| 1 | Application data storage and separate user storage | Tasks and Identity tables with migration |
| 1 | Unique ID and at least two other fields | Tasks have title/description/status/due date/owner; users have ID/email/username and Identity fields |
| 1 | Second API for registration/login and public/protected endpoints | User-confirmed single host with separate auth/task controllers, DTOs, and route groups |
| 1 | Data access layer supporting CRUD | Implemented with explicit use-case commit boundaries |
| 1 | Independent business logic and validation | Domain/Application separated; field errors mapped in API |
| 1 | Tests for data, business logic, and endpoints | Unit and real SQLite/HTTP integration tests; expand with frontend |
| 1 and 3 | TDD in development, preferred in evaluation | Red/green commits for domain, use cases, HTTP, and seed |
| 1 and 2 | Responsive, user-friendly frontend framework | React/TypeScript shell; full account/task screens pending |
| 2 | Frontend CRUD and organized components/state | Pending next slice after backend review |
| 2 | README with setup instructions | Updated for backend, demo, and current UI limits |
| 2 | Seeded demo data and credentials | Development account and three tasks; credentials tested/documented |
| 2 | GenAI task API: title, description, status, due_date, and user | Implemented; HTTP dueDate represents due_date |
| 2 | Prompt/output/validation/corrections/edge cases/auth | genai.md records prompts, examples, TDD, and corrections |
| 2 | Present story/choices/architecture/demo over Meet/Zoom with GitHub or IDE | Backend demo script ready; full presentation pending |
| 3 | Quality, readability, sufficient coverage, correct functionality | Backend checks complete; review and frontend remain |
| 3 | Optional/desirable: no browser console warnings | Verify final UI flows in frontend slice |
| 3 | GenAI fluency and critical evaluation | Prompt/review record maintained; presentation pending |

## Not specified

The PDF does not prescribe a .NET version, database, test library, frontend framework,
authentication mechanism, main CRUD domain, hosting platform, Docker, administrator role, or CI/CD.
It specifies no deadline, time limit, or numerical coverage minimum.
These choices must not be presented as Ballast Lane requirements.

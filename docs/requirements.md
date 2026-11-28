# V6 exercise requirements

Source read in full: C:/Users/vinic/Documents/Net - BLA - Technical Interview Exercise - V6.pdf (3 pages).

| Page | Requirement | Initial status |
| --- | --- | --- |
| 1 | C#/.NET, ASP.NET MVC, Web API, and storage | MVC controllers and SQLite foundation prepared |
| 1 | Clean Architecture and component independence | Four projects with dependencies pointing toward the domain |
| 1 | Informal user story, also included in the presentation | Proposed in README; presentation pending |
| 1 | CRUD API with appropriate verbs, parameters, and return values | Repository implemented; endpoints pending |
| 1 | Create a user, log in, and persist user information | Identity model mapped; flow pending |
| 1 | Storage for application data and separate storage for users | Tasks and AspNetUsers mapped; application database/migrations pending |
| 1 | Unique identifier and at least two other fields | TaskItem has Id, UserId, Title, Description, Status, DueDate; Identity has Id, UserName, Email, and additional fields |
| 1 | Second API for registration/login and public/authorized endpoints | /api/auth and /api/tasks planned; deployment ambiguity documented |
| 1 | Data access layer supporting CRUD | Implemented and tested |
| 1 | Business logic/validation independent of API and data layers | Domain and Application have no ASP.NET or EF dependencies |
| 1 | Tests for data access, business logic, and endpoints | Initial coverage across four areas; expand with each feature |
| 1 and 3 | TDD during development, preferred in evaluation | Initial domain TDD cycle completed |
| 1 and 2 | Responsive, user-friendly frontend using a framework of choice | React/TypeScript shell; complete flows pending |
| 2 | Frontend CRUD with organized components/state | Separate HTTP client; CRUD pending |
| 2 | README with setup instructions | Created with current limitations |
| 2 | Seeded demo data and credentials | Pending |
| 2 | GenAI task API example with title, description, status, due_date, and associated user | Model aligned and sample provided; HTTP implementation pending |
| 2 | Show prompt, output, validation, corrections, edge cases/authentication | Initial record in genai.md |
| 2 | Present story, choices, architecture, and demo over Meet/Zoom, sharing GitHub or IDE | Presentation pending; GitHub repository configured |
| 3 | Code quality, readability, sufficient coverage, and correct functionality | Initial validation; expand with implementation |
| 3 | Optional/desirable: no browser console warnings | Check complete flows |
| 3 | GenAI fluency and critical evaluation of generated code | Review record started |

## Not specified

The PDF does not prescribe a .NET version, database, test library, specific frontend framework,
authentication mechanism, main CRUD domain, hosting platform, Docker, administrator role, or CI/CD.
It does not specify a deadline, time limit, or numerical minimum coverage percentage.
These choices must not be presented as Ballast Lane requirements.

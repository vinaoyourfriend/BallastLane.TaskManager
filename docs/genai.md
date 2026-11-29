# GenAI development and review record

Developer: Codex. Independent reviewer: Claude Code.
The user requires English throughout. This record describes actual validation/corrections;
the reusable prompt is not claimed to be a literal internal command transcript.

## Reusable exercise prompt

> Implement a C#/.NET task management REST API with MVC controllers, Clean Architecture,
> Identity, SQLite, and a React/TypeScript frontend. Tasks have ID, title, description,
> status, due_date, and associated user. Keep Domain independent of EF/ASP.NET, with use
> cases/ports in Application and adapters in Infrastructure.
> Use separate auth/task controllers and HTTP DTOs. Derive ownership only from authenticated
> claims. Never serialize domain entities or accept client owner IDs. Validate missing dates
> and report field errors. For the same-origin SPA, use HttpOnly Identity cookies and
> antiforgery protection on all writes, including login/registration. Return API 401/403.
> Start with failing behavior tests, implement passing behavior, and refactor.
> Test real SQLite, migrations, user isolation, authentication, CSRF, and demo seed idempotence.
> Write all code, tests, messages, comments, and documentation in English.
> Work in the solution root. Separate assumptions from PDF requirements.
> Complete the backend slice and stop for independent review before frontend CRUD.

## Representative output

- Domain: TaskItem, TaskItemStatus, field-level DomainValidationException.
- Application: CreateTask/ListTasks/GetTask/UpdateTask/DeleteTask and IAccountService.
- Infrastructure: owner-scoped repository, Identity adapter, migration, Development seed.
- API: HTTP DTOs, auth/task controllers, validation handler, antiforgery filter.

Owner-scoped query:

    public Task<TaskItem?> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
        => database.Tasks.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);

HTTP adapter:

    var task = await create.ExecuteAsync(CurrentUser.GetId(User),
        new(request.Title!, request.Description ?? "", request.DueDate!.Value, request.Status!.Value),
        cancellationToken);
    return CreatedAtAction(nameof(Get), new { id = task.Id }, TaskResponse.From(task));

The adapter passes the claims-derived identity to Application and maps the entity to a public DTO.
Validation attributes run before required nullable fields are used.

## Validation evidence

- Read all three PDF pages and checked the requirements against rendered pages.
- Initial scaffold: nine domain tests failed before implementation, then passed.
- Review fixes: seven of ten revised domain tests failed against old behavior, then passed.
- Six task use-case tests failed against stubs, then passed.
- Five anonymous-task cases and one login-CSRF case failed with 404 before HTTP implementation,
  then passed with the specified 401/400 behavior.
- Demo lifecycle test failed before seeding existed, then passed with an idempotent seed.
- API tests use isolated SQLite, real migrations, and ephemeral data-protection keys.
  They cover registration, password hashes, duplicate emails, lockout, cookie flags,
  CSRF identity changes, logout revocation, CRUD, invalid payloads, and cross-user isolation.
- Further checks cover explicit commits, programming errors, persistence across file reopening,
  and Development-only API reference routes.
- See actual test output and the backend handoff for current results.

## Review-driven corrections

Claude Review 01/02 identified generated-code weaknesses, now corrected:

- Generic argument exceptions would confuse business errors with bugs. Only the dedicated
  domain validation exception maps to 400; programming failures remain server errors.
- Non-nullable DateOnly silently defaulted missing dates to year 1. HTTP uses nullable
  required fields, separate from Application commands.
- A bare WebApplicationFactory could touch the real database. ApiFactory replaces context/
  options registrations and isolates SQLite for its lifetime.
- Serializing TaskItem exposes ownership and couples HTTP to Domain. TaskResponse omits UserId.
- Deletion committed internally while other writes did not. All mutations now stage, and
  Application controls SaveChangesAsync.
- Cookie auth needed CSRF and logout revocation tests. Tokens, identity-bound renewal,
  non-redirecting 401/403, and invalidation of issued cookies are now tested.
- Reusable prompts no longer include local paths or Git setup instructions.

## Review 03 follow-up

Claude approved the backend with S7-S11 follow-up findings. Before implementation, new behavior
tests reproduced the date sentinel, inconsistent keys/metadata, internal type messages, and demo
lockout issues: 21 failed and five already passed. After the fixes, all 26 targeted tests passed.
The full Release suite passed with 93 tests, and locked dependency restore succeeded.

The domain rejects only the uninitialized date sentinel, preserving valid past dates.
Validation uses JSON field names, normalizes deserialization paths, removes redundant parameter
errors, and uses MVC's ProblemDetailsFactory for consistent metadata and tracing.
Development demo lockout is disabled by the seed; ordinary account lockout remains tested.
The user confirmed one host with separate auth/task route groups, controllers, and DTOs.
No schema change or new migration is required by these validation and seed-policy changes.
This is a backend-only follow-up for Review 04; frontend CRUD remains pending.

## Frontend slice

The reusable frontend request used the approved contracts: fetch a fresh CSRF token before every
write; send only four task fields; map canonical field errors; clear session state after protected
401; support account access, CRUD, confirmation, loading/error/empty states, responsive layout,
and tests with Vitest/Testing Library plus real API browser verification.

Ten initial API/validation tests failed against stubs, then passed. Six account/form tests failed
against the old shell/stub, then passed. Later browser tests exposed initial-focus and Tab-boundary
issues in the dialog; both were corrected and rechecked. The failure-injection test was adjusted
so React StrictMode could not consume its one-off failure before the visible request.

Three additional regressions failed before their fixes: dismissal from dialog padding and two
interrupted-response cases. The transport now clears an unauthorized session before reading a
401 body and maps body interruptions to a recoverable connection error.

Final frontend verification: 24 unit/component tests, eight real API desktop/mobile scenarios,
TypeScript build, and lint passed. The unchanged backend's 93 Release tests also passed.
Screenshots were visually inspected; tested flows produced no application console warnings or
uncaught JS errors. See the frontend handoff for exact coverage and expected HTTP failure messages.

## Review 05: correction of the console test blind spot

The earlier frontend console claim excluded standard HTTP failure messages, including every 401.
Claude caught an anonymous /me request producing a red console error on every fresh visit.
The permissive test filter had hidden this behavior. That was a defect in the generated startup
flow and in its verification, rather than an acceptable clean-console result.

Before the fix, three new backend session tests failed, nine updated frontend tests failed, and
both desktop/mobile happy-path tests failed on the actual 401 console message. The fix adds
public, uncached /api/auth/session returning 200 for either authentication state, uses it at
startup, and keeps /me protected. Happy-path tests now allow no console errors or warnings.
Wrong password, invalid registration, expired session, and injected failure are explicitly named
negative tests with only their specific expected HTTP status permitted.

The readability work is a separate behavior-preserving commit: Prettier (100 columns, single
quotes, no semicolons), extracted useTasks state logic, and TaskToolbar. Credential validation
was moved into auth and task statuses now have a single shared definition.

Final verification: 96 backend Release tests, 25 frontend tests, build, lint, formatting, and
12 browser scenarios passed. A fresh local clone also passed locked restore, tool restore,
npm ci, frontend checks, and the complete browser suite without tracked-file changes.

## Review 07: whole-codebase edge cases

The whole-codebase audit exposed valid email addresses rejected by Identity's username
character allowlist. An API regression with an apostrophe failed with 400 instead of 201;
the plus-tagged address already passed. Disabling only the username character check
made both registration and sign-in cases pass, while HTTP email validation and unique-email
validation remained in place.

The audit also found that a delete returning 404 left a stale task row. A UI test failed
before the correction, then passed when that specific result was treated as completed
deletion. Other failures still preserve the row and show an error. A separate test-first
correction removed the registration Location pointing at a protected endpoint without
automatically signing the new user in.

Readability changes and .NET formatting were committed separately from behavior fixes.
Final verification passed 98 backend tests, 26 frontend tests, 12 desktop/mobile browser
scenarios, the frontend build and lint, and both frontend/.NET formatting checks.
See [the Review 08 handoff](reviews/review-07-fixes-handoff.md) for commit-level evidence.
These results are developer verification; Review 08 remains independent.

## S18: task deleted between load and save

A final live API probe after Review 09 found that PUT and DELETE could return 500 if another
request deleted the task after it was loaded but before changes were saved.

The deterministic regression run in `6775cb4` compiled and ran eight cases: **six failed and
two passed**. Both Infrastructure cases received `DbUpdateConcurrencyException` instead of the
Application exception; both missing-row use-case cases propagated TaskNoLongerExistsException
instead of returning false; the API PUT and DELETE cases returned 500 instead of 404. The two unrelated
save-exception propagation cases already passed.

The fix in `86a0c94` translates only concurrency exceptions with a nonempty entry list where
every entry is a modified or deleted TaskItem. The Application-owned
TaskNoLongerExistsException retains the EF exception as InnerException without referencing EF.
UpdateTask and DeleteTask catch only that exception around SaveChangesAsync and return false;
the existing controllers produce 404. CreateTask and global exception handling are unchanged.

After the fix, all eight new cases passed. The targeted run including the existing orphan-task
test passed **9/9**; the orphan still receives DbUpdateException. Each race is reproduced by
deleting the loaded task through a second context on the same isolated SQLite connection,
immediately before the real save. API interference is limited to the selected task and write
operation; unrelated writes still succeed. No parallel requests, sleeps, or repeated attempts
are used to reproduce the race.

The full developer verification passed **111 backend tests** (Domain 12, Application 13,
Infrastructure 6, Api 80), **26 frontend tests**, and **12 desktop/mobile browser scenarios**.
Locked restore, npm ci, build, lint, and frontend/.NET formatting checks passed. TaskItem has
no concurrency token: simultaneous edits remain last-write-wins. No retry, schema change,
migration, or package change was introduced.

Claude Code independently reviewed and approved the fix at `2571622`. The same test selection
failed 6/9 at `6775cb4` and passed 9/9 with the fix. The full backend, frontend and browser suites
also passed. Two live probe runs, each with 40 delete/delete and 40 delete/PUT rounds, returned no
500s. EF Core logging was enabled for the second run and recorded 62 real conflicts, all handled.
Review 09 predates this fix and does not cover it.

## Concrete defect-to-test examples for the presentation

| Review finding | Generated defect or missing edge case | Correction and validation |
| --- | --- | --- |
| M3 | Omitted dueDate became default(DateOnly) | Required nullable HTTP DTO; missing-date API test returns 400 |
| S7 | Explicit 0001-01-01 still passed | Domain sentinel rule and atomic-update tests; valid past dates retained |
| S8 | Required, domain, and JSON errors used different keys | JSON metadata and path normalization; exact field-key API tests |
| S11 | Demo user locked out after mistyped passwords | Development-only seed disables demo lockout; six wrong passwords then successful login tested |
| M6 | Anonymous /me produced a console error masked by a broad allowlist | Public session 200, protected /me retained; zero-allowance happy-path browser tests fail before and pass after |
| S15 | Identity rejected valid email punctuation as an invalid username | Apostrophe registration API test failed with 400; username character check disabled while email validation stays enabled |
| S16 | A task deleted elsewhere stayed visible after a 404 | UI regression failed before; missing-task deletion now removes the row and keeps other rows |
| S18 | PUT/DELETE returned 500 when another request deleted the loaded task before save | Deterministic two-context tests failed before; narrow exception translation and use-case catches now return the existing 404 |

These examples connect the prompt/output to independent review, a failing behavior test, a
correction, and passing evidence. The review trail supports the discussion; it does not replace
understanding the code, authentication model, validation boundaries, or test limitations.

## Scope and limits

Task management, SQLite, cookies, field limits/statuses, and two APIs in one host are choices,
not extra Ballast Lane requirements. Account/CRUD flows are implemented. Optional one-command
SPA hosting is deferred; the README leads with explicit two-terminal instructions.
Review 08 approved the Review 07 follow-ups, which are merged into main. Its two optional nits
are completed with full-suite verification; see [the completion record](reviews/review-08-nits.md).
The presentation deck is ready but has not yet been delivered. Hosting and deployment remain deferred.
This is developer evidence, not Claude's approval.

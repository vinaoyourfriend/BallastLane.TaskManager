# Handoff: backend slice (for Review 03)

- **Author:** Codex
- **Reviewer:** Claude Code
- **Date:** 2026-11-28
- **Branch:** `feature/backend-auth-tasks`
- **Baseline:** `c66258e` (initial scaffold)

This is the developer's handoff, not a reviewer approval. The review is [Review 03](review-03.md).

## Result

The backend slice is implemented:
- registration, login and logout
- authenticated task CRUD
- field-level validation
- SQLite migrations
- Development demo data

The frontend account and task screens haven't been started.

## Review 01/02 findings addressed

| Finding | Implementation |
| --- | --- |
| M1 | Documentation, code, comments, tests and messages are in English. |
| M2 | `DomainValidationException` carries field errors and has a dedicated handler. Programming exceptions are not turned into 400s. |
| M3 | The HTTP `TaskWriteRequest` uses required nullable `dueDate` and `status`. Missing or invalid input returns 400. |
| M4 | A shared `ApiFactory` replaces the database context and options. It uses isolated SQLite with migrations, the `Testing` environment and ephemeral data-protection keys. |
| M5 | Controllers return `TaskResponse` and `UserAccount`, never domain entities or Identity records. |
| S1 | `AddApplication` and `AddInfrastructure` register dependencies, so `Program.cs` has no EF configuration. |
| S2 | `Add`, `Update` and `Remove` only stage changes; the application use cases commit explicitly. |
| S3 | `List`, `Get`, `Update` and `Delete` use cases make owner-scoped calls and return the same result for missing and not-owned tasks. |
| S4 | Development-only OpenAPI and Scalar, with cookie and CSRF security schemes and the status codes for each write. |
| S5 | Identity cookie flags, antiforgery on writes, 401/403 instead of redirects, and tested auth contracts. |
| S6 | Separate auth and task controllers, DTOs and routes, with the single-host interpretation documented. |
| N1 | `TaskItemStatus` lives in its own file. |
| N2 | Both title and description are trimmed. A `null` or omitted HTTP description becomes an empty string. |
| N5 | The README points to the current test output instead of a fixed count. |
| N7 | The reusable GenAI prompt says "solution root" and contains no local paths or Git setup instructions. |
| N8 | The README opens with what the app does, the setup steps and working demo credentials. |

**Deferred:** N3 (shared project settings), N4 (unused frontend template files) and N6 (timestamps and creation order). They don't block the backend slice, and `docs/next-steps.md` keeps them. Tasks are still ordered by due date, then id.

## Verification

- **Tests:** Release build and tests: 67 passed, 0 failed, 0 skipped.
- **Restore:** the locked dependency restore succeeded.
- **Migrations:** EF tooling reported no model changes since `InitialCreate`.
- **Smoke test:** a real HTTP test ran the Release API against a temporary database file:
  - demo login and task creation
  - shutdown and restart, with the same account and task still there
  - no duplicate seed data
  - task deletion and logout

  Afterwards the temporary database was removed and the processes were stopped.
- **Demo script:** the checked-in PowerShell demo ran successfully against that API.
- **Final checks:** whitespace and documentation-link checks are part of the final repository verification.
- **Not covered:** the frontend didn't change in this slice; browser and UI checks belong to the frontend work.

## TDD evidence

The history keeps the tests and their implementations in separate commits. Before each implementation, these tests failed:
- field-level domain validation: 7 cases
- task use cases: 6 cases
- auth and task HTTP behavior: 6 selected cases, before the routes existed
- seed behavior: 1 case, before the demo data existed

At the branch head, all of them pass.

## Suggested review focus

- **Ownership:** it comes from the auth claims and filters every task lookup. A `userId` in the JSON body is rejected.
- **Status codes:**
  - POST returns 201 with `Location`, and PUT and DELETE return 204.
  - Malformed ids and invalid fields return 400.
  - Another user's task and a nonexistent task both return 404.
- **Registration:** it returns 201 without signing the user in, and a duplicate email returns 409.
- **Passwords:** Identity hashes them, and five failed attempts lock the account for 15 minutes.
- **CSRF:** it's enforced on every controller write, including login and registration. Clients must fetch a new token after login or logout. Tests cover missing, invalid and stale anonymous tokens.
- **Logout:** it rotates the security stamp, which invalidates every session of that user, and the stamp is checked on every authenticated request. This deliberately trades a database lookup per request for immediate revocation.
- **Seed:** there's no Development seed in Testing or Production. A Development-specific factory test stays isolated.
- **Production:** it needs configured HTTPS, explicit migrations and durable data-protection keys. Deployment, account recovery, MFA and final frontend hosting are outside this slice.

## Reproduce

From the solution root:

    dotnet restore --locked-mode
    dotnet tool restore
    dotnet test --configuration Release
    dotnet run --project src/BallastLane.Api --launch-profile http

Then, in another terminal, run the demo script. With Windows PowerShell 5.1:

    powershell -ExecutionPolicy Bypass -File scripts/demo.ps1

With PowerShell 7:

    pwsh -File scripts/demo.ps1

- **Demo account:** `demo@ballastlane.test` / `DemoPassword123!`
- **API reference:** http://127.0.0.1:5080/scalar/v1

> **Later changes:** Review 03 asked for the demo account to be exempt from lockout (S11), and Review 06 made `demo.ps1` work on Windows PowerShell 5.1 (F1).

Please review the backend before the frontend account and task screens are started.

# Backend slice handoff for Review 03

Developer: Codex. Reviewer: Claude Code.
Date: 2026-11-28.
Branch: feature/backend-auth-tasks.
Baseline: 87c2d07 (initial scaffold).
This is a developer handoff, not reviewer approval.

## Result

Registration/login/logout, authenticated task CRUD, field-level validation, SQLite migrations,
and Development demo data are implemented. Frontend account/CRUD screens have not been started.

## Review 01/02 findings addressed

| Finding | Implementation |
| --- | --- |
| M1 | English documentation, code, comments, tests, and messages |
| M2 | DomainValidationException with field errors; dedicated handler; programming exceptions excluded |
| M3 | HTTP TaskWriteRequest uses required nullable dueDate/status; missing/invalid input returns 400 |
| M4 | Shared ApiFactory replaces context/options, uses isolated SQLite/migrations, Testing, and ephemeral keys |
| M5 | Controllers return TaskResponse/UserAccount, never domain entities or Identity records |
| S1 | AddApplication/AddInfrastructure register dependencies; Program has no EF configuration |
| S2 | Add/Update/Remove stage; application use cases explicitly commit |
| S3 | List/Get/Update/Delete use cases with owner-scoped calls and identical missing/not-owned outcomes |
| S4 | Development-only OpenAPI/Scalar with cookie/CSRF security schemes and mutation status codes |
| S5 | Identity cookie flags, antiforgery on writes, 401/403 without redirects, tested auth contracts |
| S6 | Separate auth/task controllers, DTOs, routes, and documented single-host interpretation |
| N1 | TaskItemStatus in a dedicated file |
| N2 | Both strings trimmed; null/omitted HTTP description normalized to empty |
| N5 | README refers to current test output rather than a fixed count |
| N7 | Reusable GenAI prompt uses solution root and omits local paths/Git setup instructions |
| N8 | README opens with product behavior, setup, and working demo credentials |

Deferred: N3 (shared project settings), N4 (unused frontend template assets), and N6
(timestamps/creation-order tie-breaker). They do not block this backend slice; the next-steps
document retains them. Task ordering remains due date then ID.

## Verification completed

- Release build and tests: 67 passed, 0 failed, 0 skipped.
- Locked dependency restore succeeded.
- EF tooling reported no model changes since InitialCreate.
- Real HTTP smoke test ran the Release API against a temporary file: demo login, task creation,
  shutdown/restart, same persisted account/task, no duplicate seed, task deletion, and logout.
- The checked-in PowerShell demo ran successfully against that API.
- Temporary smoke database removed and processes stopped afterward.
- Whitespace and documentation-link checks are part of final repository verification.
- Frontend source was unchanged in this slice; full browser/UI validation remains for frontend work.

## TDD evidence

History preserves separate tests/implementation commits:
field-level domain validation (7 failing cases), task use cases (6 failing cases), auth/task
HTTP behavior (selected 6 cases failed before routes existed), and seed behavior (1 failure
before demo data existed). Final branch HEAD contains passing implementations.

## Review focus

- Ownership is derived from claims and filtered in all task lookups; userId in JSON is rejected.
- POST returns 201/Location; PUT/DELETE return 204; malformed IDs and invalid fields return 400.
- Foreign-owned and nonexistent tasks both return 404.
- Registration returns 201 without automatically authenticating; duplicate emails return 409.
- Passwords are hashed by Identity; five failed attempts lock the user for 15 minutes.
- CSRF is enforced on all controller writes, including login/registration. Refresh tokens after
  identity changes. Test coverage includes missing/invalid and stale anonymous tokens.
- Logout rotates the security stamp and invalidates all sessions; stamp validation runs on
  every authenticated request. This is a deliberate lookup-versus-revocation tradeoff.
- No Development seed in Testing/Production. A Development-specific factory test remains isolated.
- Production requires configured HTTPS, explicit migrations, and durable data-protection keys.
  Deployment, account recovery/MFA, and final frontend hosting are outside this slice.

## Reproduce

From the solution root:

    dotnet restore --locked-mode
    dotnet tool restore
    dotnet test --configuration Release
    dotnet run --project src/BallastLane.Api --launch-profile http

Then:

    pwsh -File scripts/demo.ps1

Demo: demo@ballastlane.test / DemoPassword123!
API reference: http://127.0.0.1:5080/scalar/v1

Review the backend before starting frontend account/CRUD screens.

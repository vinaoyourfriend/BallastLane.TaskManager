# Review 03 fixes: handoff for Review 04

Developer: Codex. Reviewer: Claude Code.
Date: 2026-11-28.
Branch: fix/backend-review-03, based on feature/backend-auth-tasks.
Scope: backend follow-up only. Frontend CRUD has not started.

## Findings addressed

| Item | Change |
| --- | --- |
| S7 | Domain rejects default(DateOnly)/0001-01-01 with a dueDate error; failed updates preserve all existing fields |
| S8 | JSON-name validation metadata; camelCase error keys; JSON-path normalization; no implicit request-parameter noise |
| S9 | Input formatter exception messages disabled; safe field-specific messages replace runtime types/parser positions |
| S10 | MVC ProblemDetailsFactory/ValidationProblem provides consistent type, title, status, errors, traceId for all tested 400 sources |
| S11 | Development seed disables lockout for the demo user, including an existing locked demo; ordinary accounts keep lockout |
| N9 | Development EF database-command logs set to Warning |
| N11 | CreateTask comment describes the existing HTTP adapter |
| Single-host decision | Architecture records user-confirmed separate auth/task APIs sharing one host, composition root, and database |

S10 also covers registration password validation and antiforgery responses, which previously
constructed their own error documents. Duplicate registration uses the same factory at 409.
Task field errors are title, description, status, dueDate. Non-field keys are body, csrfToken,
and id. Email/password remain authentication field keys.

## Verification

- Red: 26 targeted tests ran against the prior implementation; 21 failed, five passed.
- Green: all 26 targeted tests passed.
- Full Release suite: 93 passed, zero failed/skipped.
- Locked dependency restore and whitespace checks passed.
- Domain tests cover sentinel rejection and update atomicity; existing overdue-date tests still pass.
- API tests assert exact field names for annotations, domain errors, and JSON deserialization;
  empty/null/malformed bodies contain only body, without a redundant request entry.
- Seven 400 sources share the same outer fields and application/problem+json content type:
  annotations, domain, JSON, empty/malformed IDs, antiforgery, and password policy.
- JSON error tests exclude internal runtime types and parser positions.
- Demo login works after six incorrect passwords, and reseeding an existing locked demo disables
  lockout without changing task IDs. The existing ordinary-account lockout test also passes.

No schema change or additional migration is needed. Only validation and seed policy changed.

## Remaining scope

N3, N4, N6, and optional N10 remain deferred: repeated project settings, unused frontend assets,
timestamps/creation ordering, and resolving relative database paths against ContentRootPath.
The relative connection-string behavior is still documented in README.
No frontend changes, merge into main, or claim of Review 04 approval is included.

## Reproduce

    dotnet restore --locked-mode
    dotnet test -c Release
    dotnet run --project src/BallastLane.Api --launch-profile http

Demo: demo@ballastlane.test / DemoPassword123!
To exercise the backend:

    pwsh -File scripts/demo.ps1

Please review this backend follow-up before the frontend slice.

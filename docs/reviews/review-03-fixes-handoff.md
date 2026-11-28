# Handoff: Review 03 fixes (for Review 04)

- **Author:** Codex
- **Reviewer:** Claude Code
- **Date:** 2026-11-28
- **Branch:** `fix/backend-review-03`, based on `feature/backend-auth-tasks`
- **Scope:** backend follow-up only; the frontend hadn't started

This is the developer's handoff, not a reviewer approval. The review is [Review 04](review-04.md).

## Findings addressed

| Item | Change |
| --- | --- |
| S7 | The domain rejects `default(DateOnly)` (`0001-01-01`) with a `dueDate` error. A failed update leaves every existing field unchanged. |
| S8 | Validation metadata uses the JSON names, so error keys are camelCase. JSON paths are normalized, and the implicit `request` parameter error is gone. |
| S9 | Input formatter exception messages are disabled. Safe, field-specific messages replace .NET type names and parser positions. |
| S10 | MVC's `ProblemDetailsFactory` and `ValidationProblem` give every tested 400 source the same `type`, `title`, `status`, `errors` and `traceId`. |
| S11 | The Development seed disables lockout for the demo user, including a demo user that is already locked. Other accounts keep lockout. |
| N9 | EF database-command logs are set to `Warning` in Development. |
| N11 | The `CreateTask` comment now describes the existing HTTP adapter. |
| Single-host decision | `docs/architecture.md` records the user's decision: separate auth and task APIs sharing one host, one composition root and one database. |

S10 also covers two responses that used to build their own error documents: registration password errors and antiforgery failures. Duplicate registration uses the same factory with status 409.

The error keys are:
- **task fields:** `title`, `description`, `status`, `dueDate`
- **errors not tied to a field:** `body`, `csrfToken`, `id`
- **auth fields:** `email`, `password`

## Verification

- **Red, then green:** 26 targeted tests ran against the previous implementation. 21 failed and 5 passed. After the fixes, all 26 passed.
- **Full suite:** the Release suite has 93 tests: all passed, none failed or skipped.
- **Restore and whitespace:** the locked dependency restore and the whitespace checks passed.
- **Domain:** tests cover rejecting the default date and keeping updates all-or-nothing. The existing overdue-date tests still pass.
- **Error keys:** API tests assert the exact field names for DataAnnotations, domain errors and JSON deserialization errors. Empty, `null` and malformed bodies report only `body`, without a redundant `request` entry.
- **One error shape:** seven sources of 400 responses share the same top-level fields and the `application/problem+json` content type:
  - DataAnnotations
  - domain validation
  - JSON deserialization
  - empty or malformed ids
  - antiforgery
  - password policy
- **No internals leaked:** the JSON error tests check that no .NET type names or parser positions appear.
- **Lockout:** demo login works after six wrong passwords. Reseeding an already-locked demo user disables its lockout without changing any task ids, and the existing lockout test for ordinary accounts still passes.

No schema change or new migration was needed; only validation and the seed policy changed.

## Remaining scope

- **Still deferred:**
  - N3: repeated project settings
  - N4: unused frontend files
  - N6: timestamps and creation order
  - N10 (optional): resolving the relative database path against `ContentRootPath`

  The README still documents the relative connection-string behavior.
- **Not included:** frontend changes, a merge into `main`, or any claim of Review 04 approval.

## Reproduce

    dotnet restore --locked-mode
    dotnet test -c Release
    dotnet run --project src/BallastLane.Api --launch-profile http

- **Demo account:** `demo@ballastlane.test` / `DemoPassword123!`
- **Exercise the backend** with Windows PowerShell 5.1:

      powershell -ExecutionPolicy Bypass -File scripts/demo.ps1

  or with PowerShell 7:

      pwsh -File scripts/demo.ps1

Please review this backend follow-up before the frontend slice starts.

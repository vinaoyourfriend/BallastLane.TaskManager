# Review 05 fixes: handoff for Review 06

Developer: Codex. Independent reviewer: Claude Code.
Branch: fix/frontend-review-05.
Baseline: feature/frontend-workspace at 0b4ff88.
This is a developer handoff, not a claim of independent approval.

## Changes

- M6: public, uncached GET /api/auth/session returns 200 with anonymous or authenticated state.
  Startup uses it; GET /api/auth/me remains protected.
- Happy-path desktop/mobile console checks allow no errors or warnings. Explicit negative tests
  alone permit their own expected HTTP failure: 400 registration, 401 login/session, 503 retry.
- Wrong-password feedback is tested separately from the successful demonstration.
- S12: a separate behavior-preserving commit extracts useTasks and TaskToolbar and applies Prettier.
  format and format:check scripts use printWidth 100, single quotes, no semicolons, and LF.
  Git attributes preserve those line endings in a fresh Windows checkout.
- S13: credential validation and its test moved to auth; task validation, form options, and
  toolbar use the shared statuses/statusLabels definitions.
- N17: the minimum date now has a comment explaining the S7 sentinel rule.
- GenAI record now includes concrete M3, S7, S8, S11, and M6 defect/correction/test evidence,
  including an honest explanation of the earlier console-filter blind spot.
- S14: optional single-command hosting deferred; the README leads with both terminal commands.

## Verification

- Before M6: three new backend tests failed; nine frontend tests failed; both strict happy-path
  browser tests failed on the real anonymous 401 console error.
- After M6: the new backend cases, 25 frontend tests, and 12 browser scenarios passed.
- After the pure readability refactor: 25 frontend tests and all 12 browser scenarios still passed.
- After S13: 96 Release backend tests and 25 frontend tests passed.
- Frontend build, lint, and format:check passed.

Fresh local clone at a02a2ee: locked .NET restore, local tool restore, npm ci, 25 frontend tests,
TypeScript build, lint, format:check, and all 12 real API browser scenarios passed. The clone's
working tree remained clean. Frontend LF attributes were verified by format:check after checkout.
The browser runner stopped its servers and removed its temporary database after the run.

Happy-path desktop/mobile scenarios now record zero console warnings/errors with no status-code
allowances. Wrong-password, registration-policy, expiry, and service-failure checks are separate
named negative tests. No schema migration or production deployment was required.

## Reproduce

Use the two-terminal Quick start at the top of the root README.

From frontend:

    npm ci
    npm test
    npm run build
    npm run lint
    npm run format:check
    npm run test:e2e

The browser runner builds/starts its own API/Vite instances with an isolated temporary SQLite
database and stops/removes only its own resources. It uses installed headless Edge on Windows.
No production deployment or merge into main is included.

## Remaining work

Review 06 is the next code review. Optional task creation-order ties remain unchanged (N18/N6).
Hosting/deployment choices, final presentation, and previously deferred backend nits are documented
in next-steps.md. No new schema migration is needed.

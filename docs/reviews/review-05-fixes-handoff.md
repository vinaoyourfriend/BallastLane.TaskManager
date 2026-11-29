# Handoff: Review 05 fixes (for Review 06)

- **Author:** Codex
- **Reviewer:** Claude Code
- **Date:** 2026-11-28
- **Branch:** `fix/frontend-review-05`
- **Baseline:** `feature/frontend-workspace` at `64147d2`

This is the developer's handoff, not a reviewer approval. The review is [Review 06](review-06.md).

## Changes

- **M6:** a public, uncached `GET /api/auth/session` returns 200, with either the anonymous or the signed-in state. The app calls it on startup, and `GET /api/auth/me` stays protected.
- **Console checks:**
  - The main demo-flow tests, on desktop and mobile, now allow no console errors or warnings.
  - Only the named negative tests allow their own expected HTTP failure: 400 for registration, 401 for login and session, and 503 for retry.
  - Wrong-password feedback is tested separately from the successful demo flow.
- **S12, readability:** a separate commit, with no behavior change:
  - extracts `useTasks` and `TaskToolbar`
  - applies Prettier: width 100, single quotes, no semicolons, LF line endings, with `format` and `format:check` scripts

  Git attributes keep the LF line endings in a fresh Windows checkout.
- **S13, structure:**
  - credential validation and its test moved to `auth/`
  - task validation, the form options and the toolbar use the shared `statuses` and `statusLabels`
- **N17:** the minimum-date attribute now has a comment explaining the S7 placeholder-date rule.
- **GenAI record:** `docs/genai.md` now includes concrete evidence for M3, S7, S8, S11 and M6: the defect, the correction and the test. It also honestly explains the earlier blind spot in the console filter.
- **S14:** the optional single-command hosting is deferred. The README starts with both terminal commands.

## Verification

- **Before the M6 fix:**
  - three new backend tests failed
  - nine frontend tests failed
  - both strict demo-flow browser tests failed on the real anonymous 401 console error
- **After the M6 fix:** the new backend cases, 25 frontend tests and 12 browser scenarios passed.
- **After the readability refactor:** the 25 frontend tests and all 12 browser scenarios still passed.
- **After S13:**
  - 96 Release backend tests passed, and 25 frontend tests passed
  - the frontend build, lint and `format:check` passed

**Fresh clone at `a23a8c9`:**
- **Restore:** the locked .NET restore, the local tool restore and `npm ci` succeeded.
- **Checks:** the 25 frontend tests, the TypeScript build, lint, `format:check` and all 12 browser scenarios against the real API passed.
- **Working tree:** it stayed clean.
- **Line endings:** `format:check` confirmed the LF line endings after checkout.
- **Cleanup:** the browser runner stopped its servers and removed its temporary database afterwards.

The main demo-flow scenarios on desktop and mobile now record zero console warnings or errors, with no status codes allowed. The wrong-password, registration-policy, session-expiry and server-failure checks are separate, named negative tests. No schema migration or production deployment was needed.

## Reproduce

Follow the two-terminal Quick start at the top of the root `README.md`.

Then, from `frontend`:

    npm ci
    npm test
    npm run build
    npm run lint
    npm run format:check
    npm run test:e2e

The browser test runner:
- builds and starts its own API and Vite instances against an isolated temporary SQLite database
- stops and removes only its own resources
- uses the installed headless Edge on Windows

No production deployment or merge into `main` is included in this handoff.

## Remaining work

- **Next:** Review 06 is the next code review.
- **Unchanged:** the optional tie-break for tasks with the same due date (N6/N18).
- **Documented in `docs/next-steps.md`:** hosting and deployment choices, the final presentation and the previously deferred backend nits. No new schema migration is needed.

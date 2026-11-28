# Frontend slice handoff for Review 05

Developer: Codex. Independent reviewer: Claude Code.
Date: 2026-11-28.
Branch: feature/frontend-workspace.
Baseline: main at 342fb89, including Review 04 approval.
This is a developer handoff, not a claim of reviewer approval.

## Scope delivered

- Account registration, explicit login after registration, and logout.
- Session restoration on reload and immediate clearing after a protected 401.
- Task list with status, due date, overdue highlighting, counts, status filters, and search.
- Create/edit forms with client checks and canonical server field-error mapping.
- Delete confirmation with a safe cancellation path and failure recovery.
- Loading, empty, filtered-empty, unavailable-server, and failed-write feedback.
- Responsive desktop/mobile styling and keyboard-accessible native dialogs.
- Removal of unused Vite assets and the old health-check client.
- English setup, architecture, tests, and GenAI notes.

The approved backend was not modified.

## API contract handling

Each write fetches /api/auth/csrf and uses its token only for that write. Tokens are never cached,
so a write after login/logout obtains one for the new identity. Cookies use same-origin credentials;
no authentication material is persisted in browser storage.

Task payloads explicitly select title, description, status, dueDate; id/userId cannot leak through
structural typing. Update uses the API's 204 response and the same normalized fields to update the
local row. Registration succeeds without automatically authenticating.

Known field errors appear by inputs. Unknown/form-level errors, including body and csrfToken,
appear in the alert area. Inputs retain their values after failed writes. Protected 401 responses
clear user/task state before reading the response body; expected anonymous /me and invalid login
401s show account access instead of an expiry loop.

Date-only formatting uses UTC for display, while overdue comparison uses the local calendar date.
Valid past dates remain supported. The domain's default date sentinel and year zero are rejected
in the frontend form.

## Verification completed

- Vitest / Testing Library: 24 tests passed across seven files.
- TypeScript production build passed, including test/config type checks.
- Lint completed without warnings.
- Playwright: eight real API scenarios passed across desktop and mobile.
- Backend regression suite: 93 Release tests passed; locked NuGet restore succeeded.
- Backend build used by browser tests: zero warnings/errors.
- Browser screenshots were inspected for account access, workspace, and dialog layouts.
- Tested 1440px desktop, 390px mobile, and overflow checks at 1024px/320px.
- No application console warnings or uncaught JavaScript errors in the tested flows.

Expected 400/401 responses from negative authentication/validation scenarios, plus an intentionally
injected 503 retry case, remain visible as HTTP failures in DevTools. Browser assertions exempt
only their standard network-error messages; application warnings, runtime errors, and other console
errors fail the tests.

## Behavior coverage

API tests cover fresh tokens, cookie credentials, exact PUT payloads, error mapping, protected
401s (including interrupted bodies), cancellation, network/server errors, and response guards.

Component tests cover registration without auto-login, sign-in/out, expired sessions, connection
retry, required fields, trimmed lengths, inline/form errors, preserved values, creation/update,
confirmation/cancellation/deletion failures, overdue dates, and safe backdrop dismissal.

Browser scenarios cover:
1. Registration/password validation, full task CRUD, reload persistence, deletion confirmation,
   logout, and login again.
2. Separate users and cross-user 404, followed by server-side logout and UI session clearing.
3. Failed task loading and recovery without losing the session.
4. Demo workspace, search, initial focus, keyboard cycling, Escape/opener restoration,
   screenshots, and horizontal-overflow checks.

## TDD and corrections

- Ten API/validation tests failed against the initial stubs, then passed.
- Six account/form tests failed against the old shell/stub, then passed.
- Real browser checks exposed missing initial dialog focus and focus escaping at a Tab boundary.
  Explicit initial focus and wrapping fixed these; Escape and opener restoration were then verified.
- The retry browser test now holds its injected failure until the user retries, so React StrictMode's
  development request cycle cannot consume the one-off failure.
- Three final regressions failed before fixes: click-on-padding dismissal and two interrupted-body
  cases. All passed afterward. Separate commits retain failing specifications and fixes.

## Reproduce

From the solution root, run the backend:

    dotnet restore --locked-mode
    dotnet run --project src/BallastLane.Api --launch-profile http

In another terminal:

    cd frontend
    npm ci
    npm run dev

Open http://127.0.0.1:5173.
Demo: demo@ballastlane.test / DemoPassword123!

For automated checks from frontend:

    npm test
    npm run build
    npm run lint
    npm run test:e2e

The browser runner builds/starts its own servers against a temporary SQLite database,
then cleans up. Windows defaults to installed headless Edge; other platforms need Playwright
Chromium installed. See frontend/README.md for channel/port overrides.

## Known limits

Production hosting/deployment and presentation are pending. No production deployment was performed.
Screen selection is driven by session state rather than URL routes; there are no deep links.
Search/filtering is local to the loaded list, appropriate for this exercise's unpaginated API.
Native date picker appearance follows the browser locale.
Optional backend nits remain listed in next-steps.md.

Please review this frontend slice before merging it into main.

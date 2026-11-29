# Handoff: frontend slice (for Review 05)

- **Author:** Codex
- **Reviewer:** Claude Code
- **Date:** 2026-11-28
- **Branch:** `feature/frontend-workspace`
- **Baseline:** `main` at `14f9eff`, which includes the Review 04 approval

This is the developer's handoff, not a reviewer approval. The review is [Review 05](review-05.md).

## Scope delivered

- **Accounts:**
  - registration, then an explicit login; registering doesn't sign you in
  - logout
- **Session:**
  - the session is restored on reload
  - it's cleared immediately when a protected request returns 401
- **Task list:** status, due date, overdue highlighting, counts, status filters and search.
- **Forms:** create and edit forms with client-side checks, and server field errors shown next to the matching inputs.
- **Delete:** a confirmation dialog with a safe way to cancel, and recovery if the delete fails.
- **States and feedback:**
  - loading
  - empty, and empty after filtering
  - server unavailable
  - a failed save
- **Layout:** responsive desktop and mobile styling, and keyboard-accessible native dialogs.
- **Cleanup:** the unused Vite template files and the old health-check client are removed.
- **Docs:** English setup, architecture, test and GenAI notes.

The approved backend wasn't modified.

## How the API contract is handled

- **CSRF:** every write fetches `/api/auth/csrf` and uses that token for that write only. Tokens are never cached, so a write after login or logout gets a token for the new identity.
- **Credentials:** cookies are sent with same-origin requests. No authentication data is kept in browser storage.
- **Payloads:** task payloads pick exactly `title`, `description`, `status` and `dueDate`, so `id` or `userId` can't slip in.
- **Updates:** an update relies on the API's 204 response and applies the same normalized fields to the local row.
- **Errors:**
  - Known field errors appear next to their inputs. Unknown and form-level errors, including `body` and `csrfToken`, appear in the alert area.
  - Inputs keep their values after a failed save.
- **401s:**
  - A protected 401 clears the user and task state before the response body is read.
  - An anonymous 401 from `/me` or a failed login shows the sign-in screen, without an expiry loop.
- **Dates:**
  - Due dates are displayed with UTC formatting; whether a task is overdue is decided by the local calendar date.
  - Past dates are allowed. The form rejects the domain's default-date placeholder and year zero.

> **Superseded by Review 05 (M6):** the anonymous `GET /api/auth/me` returned 401, which logged a console error on every signed-out visit. Startup now calls the public `GET /api/auth/session`, which always returns 200.

## Verification

- **Unit and component tests:** Vitest with Testing Library: 24 tests passed across seven files.
- **Build:** the TypeScript production build passed, including type checks of the tests and config.
- **Lint:** finished without warnings.
- **Browser tests:** Playwright: eight scenarios passed against the real API, on desktop and mobile.
- **Backend:**
  - The 93 Release tests passed, and the locked NuGet restore succeeded.
  - The backend build used by the browser tests had zero warnings and errors.
- **Visual checks:**
  - Screenshots of the sign-in screen, the workspace and the dialogs were inspected.
  - Widths tested: 1440px desktop and 390px mobile, plus horizontal-overflow checks at 1024px and 320px.
- **Console:** no application warnings or uncaught JavaScript errors in the tested flows.

The negative scenarios deliberately trigger 400 and 401 responses, and one injected 503 tests the retry path. These still show as HTTP failures in DevTools. The browser checks exempt only the browser's standard network-error messages; any application warning, runtime error or other console error fails the test.

> **Corrected by Review 05:** that exemption applied to every test, so it also hid the 401 that a normal signed-out visit produced. The exemptions are now opt-in, one test at a time; see [the Review 05 fixes handoff](review-05-fixes-handoff.md).

## Behavior covered by tests

**API client tests:**
- a fresh CSRF token for every write
- cookie credentials
- exact PUT payloads
- error mapping
- protected 401s, including responses whose body was interrupted
- cancellation
- network and server errors
- response shape checks

**Component tests:**
- registration without auto-login, then sign-in and sign-out
- expired sessions and retrying a failed connection
- required fields, length limits after trimming, inline and form-level errors, and keeping values after an error
- creating and updating tasks
- delete: confirmation, cancellation and failures
- overdue dates
- closing a dialog by clicking its backdrop, safely

**Browser scenarios:**
1. Registration with password validation, full task CRUD, persistence after reload, delete confirmation, logout, and signing in again.
2. Two separate users, with a 404 across users, followed by a server-side logout that clears the session in the UI.
3. A failed task load, and recovery without losing the session.
4. The demo workspace:
   - search
   - initial focus and Tab cycling
   - Escape closing a dialog and returning focus to the button that opened it
   - screenshots and horizontal-overflow checks

## TDD and corrections

- **Red, then green:**
  - Ten API and validation tests failed against the first stubs, then passed.
  - Six account and form tests failed against the old shell and stubs, then passed.
- **Real browser checks** found two focus problems:
  - dialogs didn't set initial focus
  - Tab could move focus out of a dialog at its first or last control

  Setting focus explicitly and wrapping Tab fixed both, and Escape plus focus return were then verified.
- **Retry test:** the browser retry test now holds its injected failure until the user retries. Otherwise React StrictMode's double request in development could use up the one-time failure.
- **Final regressions:** three tests failed before their fixes:
  - a click on the dialog's padding closed it
  - two responses with an interrupted body

  All three passed afterwards. The failing tests and the fixes are in separate commits.

## Reproduce

From the solution root, start the backend:

    dotnet restore --locked-mode
    dotnet run --project src/BallastLane.Api --launch-profile http

In another terminal:

    cd frontend
    npm ci
    npm run dev

Open http://127.0.0.1:5173 and sign in as `demo@ballastlane.test` / `DemoPassword123!`.

Automated checks, from `frontend`:

    npm test
    npm run build
    npm run lint
    npm run test:e2e

The browser test runner:
- builds and starts its own servers against a temporary SQLite database, and cleans up afterwards
- uses the installed headless Edge on Windows; other platforms need Playwright's Chromium

See `frontend/README.md` to change the browser channel or ports.

## Known limits

- **Not done yet:** production hosting, deployment and the presentation.
- **No URL routes:** the screen shown depends on the session state, so there are no deep links.
- **Search:** search and filters work on the loaded list, which suits this exercise's unpaginated API.
- **Date picker:** the native date picker looks different depending on the browser locale.
- **Backend nits:** the optional ones are still listed in `docs/next-steps.md`.

Please review this frontend slice before it's merged into `main`.

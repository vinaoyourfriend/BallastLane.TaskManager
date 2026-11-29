# Task Manager frontend

React 19, TypeScript 7, and Vite 8. All content is in English.
The application provides registration, login/logout, and an owner-scoped task workspace.

## Run

Start the backend using the root README, then:

    npm ci
    npm run dev

Open http://127.0.0.1:5173. Vite proxies /api to http://127.0.0.1:5080.
The Development demo credentials are documented in the root README.

## Verification

    npm test
    npm run build
    npm run lint
    npm run format:check
    npm run test:e2e

Vitest and Testing Library cover the API client, account flows, forms, validation, task state,
failed requests, safe modal dismissal, and date handling. Tests are also type-checked by the build.

The browser command builds the backend, starts isolated API/Vite servers on ports 5090/5180,
creates a temporary SQLite database with demo data, runs desktop/mobile Playwright scenarios,
then stops both servers and removes only the database files it created.
It does not use the application database or the user's browser profile.

Windows uses the installed Microsoft Edge in headless mode. On other platforms, install
Playwright Chromium once with:

    npx playwright install chromium

PLAYWRIGHT_CHANNEL can select another installed Playwright-supported channel.
E2E_API_PORT/E2E_WEB_PORT can override test ports. Occupied ports cause a clear error instead
of attaching to or stopping an existing server.

Browser screenshots are saved under test-results, with traces retained on failure.
These outputs and playwright-report are ignored by Git.
To test an already running application instead:

    npm run test:e2e:run

That command defaults to http://127.0.0.1:5173; E2E_BASE_URL overrides the address.

## Structure

- src/api: transport, runtime response guards, HTTP errors, and TypeScript contracts.
- src/auth: account form, credential validation, and authentication feedback.
- src/tasks: useTasks state hook, workspace, toolbar, list, forms, confirmation, dates, and task validation.
- src/components: brand/icons, field messages, and native dialog with focus management.
- src/forms.ts: error mapping and focus helpers.
- src/App.tsx: startup session check, in-memory user state, and screen selection.
- e2e: real API browser scenarios.

Every write fetches a fresh identity-bound antiforgery token. Cookies stay HttpOnly; no session
token or password is stored in localStorage/sessionStorage. Task writes explicitly select only
title, description, status, and dueDate. Protected 401 responses immediately clear the workspace.
Startup uses the public /api/auth/session endpoint: anonymous and authenticated states both
return 200. The separate /api/auth/me endpoint remains protected. Wrong login credentials still
return 401 and are handled as a form error.

Dialogs use the browser top layer and inert background, explicit initial focus, Tab wrapping,
Escape handling, and restoration to the opener. Busy writes prevent dismissal.
Date-only values are formatted without timezone shifts; overdue checks use the local calendar day.

The frontend uses state-driven screens rather than URL routes. The presentation deck is ready
but has not yet been delivered. Production same-origin hosting and deployment remain deferred.

## Readability and console checks

Prettier uses printWidth 100, no semicolons, and single quotes. Run npm run format to apply it,
and npm run format:check to verify it. Git attributes keep frontend line endings at LF on checkout.

Happy-path browser scenarios allow no console errors or warnings. Only explicitly named and
tagged negative tests permit their specific expected HTTP status messages (400, 401, or 503).
Wrong-password feedback is tested separately from the clean demonstration flow.

# Review 05: Frontend slice

**Reviewer:** Claude Code (Opus 5.5)
**Author:** Codex
**Scope:** Branch `feature/frontend-workspace`, commits `449a63e..0b4ff88` (8 commits) on top of merge `342fb89` on `main`.
**Verification run by reviewer:**
- Backend `dotnet test -c Release`: 93/93 passed.
- Frontend `npm ci`, `npm test` (Vitest): **24/24 passed**. `npm run build`: OK. `npm run lint`: clean.
- `npm run test:e2e` (Playwright, isolated temporary DB, desktop + mobile): **8/8 passed**.
- Manual run in a browser against a scratch DB, as the demo user:
  - Empty submit shows the field errors and focuses the first invalid field.
  - Create: the title is trimmed, a past date is flagged "Overdue", and the counters update.
  - Edit to Done, then a reload shows the change persisted and the session survived.
  - Delete with confirmation.
  - At mobile 375px, the layout reflows with no horizontal overflow.

## Verdict

**Approved after one Must fix.** The UI is polished, responsive and accessible: labelled fields, `aria-invalid` and `aria-describedby`, a focus-trapped `<dialog>`, and keyboard dismissal that is blocked while a request is busy. State is simple and local, with no unneeded libraries. The API client validates responses at runtime, fetches a fresh CSRF token for every write, and sends only the four task fields. All the Review 03/04 contract notes were followed. The red/green commit pairs continue.

---

## Must

### M6. The browser console shows an error on every anonymous visit
Opening the app signed out runs `GET /api/auth/me`, which returns **401**. Chrome/Edge then log `Failed to load resource: the server responded with a status of 401 (Unauthorized)` as a red **error**. The panel will see it the moment they open DevTools, and the PDF says *"Optional but desired: no warnings in the browser console."*

The e2e suite misses this because `workspace.spec.ts:15-17` explicitly **allows** 400/401 "Failed to load resource" messages.

Fix (backend + frontend, test-first):
1. Add a public `GET /api/auth/session` that always returns **200**: `{ "authenticated": false }` or `{ "authenticated": true, "user": { id, email } }`. Keep `GET /api/auth/me` protected; it's the demo of an authorized endpoint the PDF asks for.
2. On startup, the frontend calls `/api/auth/session` instead of `/me`.
3. Tighten the e2e console filter. A clean "open app → sign in → CRUD → sign out" run must produce **zero** console errors, with nothing allowed. Keep the 400/401 allowance only in tests that deliberately trigger an error (wrong password, expired session, failed request), and name each test that allows them.
4. While you're there, also check the wrong-password path. A 401 from `POST /login` is correct REST and can stay; but make sure the *happy-path* demo the panel watches produces a clean console.

## Should

### S12. Format the frontend for readability; the panel will read it
The code is correct but dense. There are **44 lines over 120 characters** (Workspace.tsx 15, TaskForm.tsx 10, AuthScreen.tsx 6, App.tsx 5…), several statements per line (`setRegistering(false); setPassword('')`), and JSX with many sibling elements on one line. "Readable / adheres to best practices" is an explicit criterion, and the panel will screen-share these files.
- Add Prettier (`printWidth: 100`, `semi: false`, `singleQuote: true` to match the current style), a `format` script and a `format:check` step, and run it once.
- Split `Workspace.tsx` (~125 lines, 10 `useState`s). For example, extract a `useTasks(api)` hook (load, refresh, create, update and remove, plus the phase/error state) and a `TaskToolbar` component (filter tabs and search). The extracted hook is easy to unit-test and easy to explain in the presentation.
- Do this as a **pure refactor commit** with no behavior change. The existing Vitest + Playwright suites prove it.

### S13. Small structure fixes
- `validateCredentials` lives in `tasks/validation.ts`. Move it to `auth/validation.ts`.
- `validateTask` hard-codes `['ToDo', 'InProgress', 'Done']`. Reuse `statuses` from `api/types.ts`.
- The `TaskForm` status `<option>`s duplicate `statusLabels`. Map over `statuses` and `statusLabels` instead.

### S14. (Optional, if time allows) One-command demo
Today the demo needs two terminals (API + Vite). Serving the built SPA from the API is optional, but it would make the README's setup a single command and match the "same-origin" story in `architecture.md`: in non-Development, `UseDefaultFiles` + `UseStaticFiles` + `MapFallbackToFile("index.html")`, with the build copying `frontend/dist` into `wwwroot`. If you skip it, make sure the README's two-terminal instructions are the first thing a reader sees.

## Nit
- **N17.** `TaskForm` date input has `min="0001-01-02"`. It's harmless, but a reader will wonder why. Drop it, or add a comment that it mirrors the S7 domain rule.
- **N18.** Task ordering is still due date, then `id` (N6). The tie-break looks random when two tasks share a date. It's low priority now.

---

## Before submission (deadline Mon 2026-11-30, 15:30 BRT)

The code is close to done. The remaining time should go to the items that are scored:
1. **`docs/genai.md`**: the PDF's GenAI section asks for (a) the prompt you'd use, (b) representative output, and (c) how you validated it, corrected it, and handled edge cases, auth and validation. The `docs/reviews/` trail gives concrete evidence for (c). For example: M3 (an omitted `dueDate` became `0001-01-01`), S7 (that same date still accepted on input), S8 (inconsistent error keys), S11 (demo lockout), and M6 (a console error hidden by a permissive test filter). Each is an AI-generated defect that was caught and fixed with a test.
2. **README**: confirm that a fresh clone → setup → demo works exactly as written. Codex can do that from a clean checkout.
3. **Presentation outline**: the user story, an architecture diagram (the 4 projects + React), the TDD history (the red/green commits), the demo script, and the GenAI story.
4. **Before going public**: scan for personal data and local paths. Reviews 02/03 were cleaned already.

## Instructions for Codex

1. Fix **M6** test-first (backend endpoint test → frontend client test → tightened e2e).
2. Then **S12** (formatting + `Workspace` split as a pure refactor) and **S13**. S14 is optional.
3. Then update `docs/genai.md` as described above.
4. Hand back for **Review 06**. It should be the final code review; after it, only docs and presentation work remain.

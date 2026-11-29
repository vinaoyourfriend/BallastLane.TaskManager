# Review 05: Frontend slice

- **Reviewer:** Claude Code (Opus 5.5)
- **Author:** Codex
- **Date:** 2026-11-28
- **Scope:** Branch `feature/frontend-workspace`, 8 commits (`b85d965..64147d2`) on top of the merge commit `14f9eff` on `main`. Codex's notes: [frontend slice handoff](frontend-slice-handoff.md).
- **Verification:**
  - Backend `dotnet test -c Release`: 93/93 passed.
  - Frontend: `npm ci`, then `npm test` (Vitest): **24/24 passed**. `npm run build`: OK. `npm run lint`: clean.
  - `npm run test:e2e` (Playwright, isolated temporary database, desktop + mobile): **8/8 passed**.
  - Manual run in a browser, as the demo user, against a scratch database:
    - An empty submit shows the field errors and focuses the first invalid field.
    - Create: the title is trimmed, a past date is flagged "Overdue", and the counters update.
    - Edit to Done, then reload: the change persisted and the session survived.
    - Delete asks for confirmation.
    - At 375px (phone width), the layout reflows with no horizontal overflow.

## Verdict

**Approved after one Must fix (M6).** The UI is polished, responsive and accessible:
- every field has a label, with `aria-invalid` and `aria-describedby` for errors
- the `<dialog>` keeps keyboard focus inside it
- Escape can't close a dialog while a request is in progress

State stays simple and local, with no unneeded libraries. The API client checks response shapes at runtime, fetches a fresh CSRF token for every write, and sends only the four task fields. All the Review 03/04 contract notes were followed, and the red/green commit pairs continue.

---

## Must

### M6. The browser console shows an error on every signed-out visit
When the app opens signed out, it calls `GET /api/auth/me`, which returns **401**. Chrome and Edge then log `Failed to load resource: the server responded with a status of 401 (Unauthorized)` as a red **error**. The panel will see it as soon as they open DevTools, and the PDF says *"Optional but desired: no warnings in the browser console."*

The e2e suite misses it because `workspace.spec.ts` (lines 15–17) explicitly **allows** 400 and 401 "Failed to load resource" messages.

Fix it test-first, in the backend and the frontend:
1. Add a public `GET /api/auth/session` that always returns **200**, with either `{ "authenticated": false }` or `{ "authenticated": true, "user": { id, email } }`. Keep `GET /api/auth/me` protected; it's the example of an authorized endpoint the PDF asks for.
2. On startup, call `/api/auth/session` instead of `/me`.
3. Tighten the e2e console check. A normal run (open the app → sign in → CRUD → sign out) must produce **zero** console errors, with no exceptions allowed. Allow 400/401 only in tests that trigger an error on purpose (wrong password, expired session, failed request), and name each test that allows them.
4. Check the wrong-password path too. A 401 from `POST /login` is correct REST and can stay, but the demo flow the panel watches must produce a clean console.

## Should

### S12. Format the frontend for readability
The code is correct but dense:
- 44 lines are over 120 characters (`Workspace.tsx` 15, `TaskForm.tsx` 10, `AuthScreen.tsx` 6, `App.tsx` 5…).
- Some lines hold several statements, e.g. `setRegistering(false); setPassword('')`.
- Some JSX lines hold many sibling elements.

Readability is an explicit criterion, and the panel will screen-share these files.
- **Formatting:** add Prettier with `printWidth: 100`, `semi: false` and `singleQuote: true` to match the current style. Add `format` and `format:check` scripts, and run the formatter once.
- **Split `Workspace.tsx`** (about 125 lines, 10 `useState` calls):
  - a `useTasks(api)` hook for loading, refreshing, creating, updating and removing tasks, with its loading and error state
  - a `TaskToolbar` component for the filter tabs and search

  The hook is easy to unit-test and easy to explain in the presentation.
- **Commit:** do this as a pure refactor commit with no behavior change. The existing Vitest and Playwright suites prove that.

### S13. Small structure fixes
- `validateCredentials` lives in `tasks/validation.ts`; move it to `auth/validation.ts`.
- `validateTask` hard-codes `['ToDo', 'InProgress', 'Done']`; reuse `statuses` from `api/types.ts`.
- The status `<option>`s in `TaskForm` duplicate `statusLabels`; generate them from `statuses` and `statusLabels`.

### S14. One-command demo (optional, if time allows)
The demo currently needs two terminals, one for the API and one for Vite. Serving the built frontend from the API would make setup a single command and match the same-origin design in `architecture.md`. Outside Development, use `UseDefaultFiles` + `UseStaticFiles` + `MapFallbackToFile("index.html")`, and have the build copy `frontend/dist` into `wwwroot`. If you skip this, make sure the README's two-terminal steps are the first thing a reader sees.

## Nit

- **N17.** The `TaskForm` date input has `min="0001-01-02"`. It's harmless, but a reader will wonder why. Drop it, or add a comment that it mirrors the S7 domain rule.
- **N18.** Tasks are still ordered by due date, then `id` (see N6), so the order looks random when two tasks share a date. Low priority now.

---

## Before submission (deadline: Mon 2026-11-30, 15:30 BRT)

The code is close to done. Spend the remaining time on what's scored:
1. **`docs/genai.md`.** The PDF's GenAI section asks for:
   - (a) the prompt you would use
   - (b) representative output
   - (c) how you validated and corrected it, and handled edge cases, auth and validation

   The review trail in `docs/reviews/` is concrete evidence for (c). Each of these was a defect in AI-written code that was caught and then fixed with a test:
   - M3: an omitted `dueDate` became `0001-01-01`
   - S7: that same date was still accepted when sent explicitly
   - S8: inconsistent error keys
   - S11: demo-account lockout
   - M6: a console error hidden by a permissive test filter
2. **README.** Confirm that a fresh clone, setup and demo work exactly as written. Codex can check this from a clean checkout.
3. **Presentation outline.** Cover the user story, an architecture diagram (the four projects and React), the TDD history (the red/green commits), the demo script and the GenAI story.
4. **Before going public.** Scan for personal data and local paths. Reviews 02 and 03 were already cleaned.

## Instructions for Codex

1. Fix M6 test-first: backend endpoint test → frontend client test → stricter e2e check.
2. Then S12 (formatting, and the `Workspace` split as a pure refactor) and S13. S14 is optional.
3. Then update `docs/genai.md` as described above.
4. Hand back for Review 06. It should be the last code review; after it, only docs and presentation work remain.

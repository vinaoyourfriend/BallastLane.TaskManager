# Review 06: Review 05 fixes (final code review)

**Reviewer:** Claude Code (Opus 5.5)
**Author:** Codex
**Scope:** Branch `fix/frontend-review-05`, commits `18e3621..05fc24f` (8 commits) on top of `feature/frontend-workspace`.
**Verification run by reviewer:**
- Backend `dotnet test -c Release`: **96/96 passed**.
- Frontend `npm ci` + `npm test`: **25/25 passed**. Build OK, lint clean, `npm run format:check` clean.
- `npm run test:e2e`: **12/12 passed** (desktop + mobile). The happy-path test now allows **no** console errors.
- Manual browser run in a fresh tab against a scratch DB: anonymous load → sign in as the demo user → create a task → sign out. **The console showed zero warnings or errors.** Every API call returned 200, 201 or 204: `GET /api/auth/session` 200, `csrf` 200, `login` 200, `tasks` 200, `POST tasks` 201, `logout` 204. The only `ERR_ABORTED` entries are React StrictMode's dev-only double effect cancelling its first fetch. They don't log to the console and don't happen in a production build.
- `git grep` found no personal data or local paths in tracked files.

## Verdict

**Approved. Code review is complete.** All findings from Reviews 01–05 are fixed or deliberately deferred with a documented reason.

| Item | Status |
| --- | --- |
| M6 console 401 | Fixed. The public `GET /api/auth/session` always returns 200, and `/api/auth/me` stays protected as the authorized-endpoint demo. It's test-first: backend `SessionEndpointTests` → client test → e2e. |
| M6 e2e blind spot | Fixed. Allowances are opt-in per test through `@negative-400/401/503` tags, and the happy path allows nothing. That fixes the root cause, not just the symptom. |
| S12 readability | Fixed. Prettier is configured with `format`/`format:check`. `useTasks` hook and `TaskToolbar` are extracted, as a pure refactor commit (`901155b`). |
| S13 structure | Fixed. `auth/validation.ts` exists, and the code reuses `statuses`/`statusLabels`. |
| S14 one-command demo | Not done. That's acceptable; the README leads with the two-terminal steps. |
| N6/N18 ordering tie-break | Deferred. Documented. |

Remaining nits, not worth delaying for: `Workspace.tsx` is still 242 lines, though it's mostly JSX after formatting. 8 lines are over 100 characters, all long strings Prettier won't break.

## Addendum: fresh-clone check of `main` (`c7275d4`)

The reviewer cloned `main` into an empty folder and followed the README exactly. `restore --locked-mode`, `tool restore`, `npm ci`, `dotnet run --launch-profile http` and `npm run dev` all worked. The app opened on :5173 with a clean console, `/api/auth/session` returned 200 through the proxy, and Scalar loaded. Two small fixes for Codex:

- **F1. `scripts/demo.ps1` fails on Windows PowerShell 5.1.** `[Microsoft.PowerShell.Commands.WebRequestSession]::new()` throws `TypeNotFound`, because that type isn't loaded until a web cmdlet has run. The README says `pwsh`, but PowerShell 7 isn't installed on the demo machine. Replace it with `New-Object Microsoft.PowerShell.Commands.WebRequestSession`, which the reviewer verified: the full demo passes under 5.1. Then document `powershell -ExecutionPolicy Bypass -File scripts/demo.ps1` alongside `pwsh -File …`.
- **F2. The README intro is stale.** It says *"The frontend follow-up is ready for Review 06"*. Replace it with a final description of what the app does. Remove review-process wording from the README; that history belongs in `docs/`.

**F1/F2 status:** Both are fixed in the working tree. The reviewer ran `powershell -ExecutionPolicy Bypass -File scripts/demo.ps1` under Windows PowerShell 5.1, and the full flow passed (login, list, create, read, update, delete, logout). The new README intro is accurate. One suggestion: the README no longer links to `docs/reviews/`. Add one line, e.g. "Review history: [docs/reviews](docs/reviews/)", so the panel can find the AI-review trail. **Codex: commit and push these changes to `main`.**

## Before going public

1. Merge `feature/frontend-workspace` and `fix/frontend-review-05` into `main`, and delete the merged feature branches, or keep them as history; either is fine.
2. Fresh-clone check: the handoff says Codex did one (`05fc24f`). Repeat it once on `main` after the merge.
3. **Commit metadata:** every commit's author email is visible on GitHub once the repo is public. If you'd rather not expose a personal address, rewrite the authors to your GitHub `noreply` address *before* making the repo public. That's the user's decision; the code doesn't depend on it.
4. Presentation: the user story, the architecture (4 projects + React), the TDD history (red/green commits), a live demo, and the GenAI story from `docs/genai.md` § "Concrete defect-to-test examples".

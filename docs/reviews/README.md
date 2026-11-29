# Review history

This project was built by two AI agents with separate roles. **Codex** wrote the code and **Claude Code** reviewed it independently. After each slice, Codex wrote a handoff describing what it changed and how it verified it. Claude Code then:
- ran the tests itself
- probed the running API and used the app in a browser
- wrote a review

The user passed each review back to Codex, and Codex fixed the findings test-first, with the failing test and the fix in separate commits.

The trail is the evidence for the exercise's GenAI criterion: how AI-generated code was validated, which defects were found, and how they were corrected.

## Reading order

| # | Document | What happened | Verdict |
| --- | --- | --- | --- |
| 1 | [Review 01](review-01.md) | Initial scaffold reviewed; 5 Must, 6 Should, 6 Nit findings | Changes requested |
| 2 | [Review 02](review-02.md) | Docs translated to English (M1) | M1 done |
| 3 | [Backend slice handoff](backend-slice-handoff.md) | Codex: auth, task CRUD, migrations, seed | — |
| 4 | [Review 03](review-03.md) | Backend slice reviewed, with live API probing | Approved, with 5 follow-ups (S7–S11) |
| 5 | [Review 03 fixes handoff](review-03-fixes-handoff.md) | Codex: validation contract and demo lockout | — |
| 6 | [Review 04](review-04.md) | Backend follow-ups re-verified | Approved |
| 7 | [Frontend slice handoff](frontend-slice-handoff.md) | Codex: React workspace, Vitest, Playwright | — |
| 8 | [Review 05](review-05.md) | Frontend reviewed in a real browser | Approved after M6 (console error) |
| 9 | [Review 05 fixes handoff](review-05-fixes-handoff.md) | Codex: session endpoint, stricter console checks, refactor | — |
| 10 | [Review 06](review-06.md) | Final code review and a fresh-clone check | Approved |
| 11 | [Review 07](review-07.md) | Whole-codebase audit: security, correctness and cleanup passes | Still approved; 3 Should (S15–S17) |
| 12 | [Review 07 fixes handoff](review-07-fixes-handoff.md) | Codex: email punctuation, stale deletion, readability and formatting | — |
| 13 | [Review 08](review-08.md) | Review 07 fixes re-verified, with live API probing | Approved |
| 14 | [Review 08 nits](review-08-nits.md) | Codex: clearer SQLite exception filter and consistent required-field messages | — |
| 15 | [Review 09](review-09.md) | N29/N30 re-verified; code review closed | Approved |

## Conventions

- **Severity:**
  - **Must** blocks the next step.
  - **Should** is a clear improvement.
  - **Nit** is optional.
- **Finding ids:** M1, S1, N1 and so on, numbered continuously across all reviews. A later review refers to an earlier finding by its id.
- **Notes added later:** where a later review corrected a claim in an earlier document, the earlier document has a note pointing to the correction.

## Defects found by review and fixed with a test

| Finding | Defect in the AI-written code | Found by |
| --- | --- | --- |
| M3 | An omitted `dueDate` silently became `0001-01-01`. | Code reading |
| S7 | The same date was still accepted when sent explicitly. | Live API probe |
| S8 | Error keys came in three different styles (`Title`, `title`, `$.dueDate`). | Live API probe |
| S9 | JSON errors exposed .NET type names. | Live API probe |
| S11 | Five mistyped passwords would lock the demo account during the live demo. | Live API probe |
| M6 | Every signed-out visit logged a 401 error in the browser console, and a permissive test filter hid it. | Manual browser run |
| F1 | The demo script failed on Windows PowerShell 5.1. | Fresh-clone check |
| S15 | Identity rejected valid email punctuation because email doubled as the username. | Live API probe |
| S16 | A task already deleted elsewhere remained in the workspace after a 404. | Whole-codebase audit |
| S18 | PUT/DELETE returned 500 when a task was deleted between load and save. | Live API probe |

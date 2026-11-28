# Next steps

## Backend checkpoint: Review 03 follow-up ready for Review 04

Domain validation fixes, explicit commit boundaries, task use cases, cookie authentication,
antiforgery, HTTP CRUD, isolated tests, migration, Development seed, and API reference are implemented.
Review 03 approved the backend. The S7-S11 follow-up plus N9/N11 is implemented; see
review-03-fixes-handoff.md in docs/reviews for validation-contract changes and verification.
This follow-up contains backend fixes only; frontend CRUD has not started.

## Next work

1. **Claude Review 04.** Review fix/backend-review-03 before frontend CRUD.
   Resolve functional/security findings with behavior tests and small commits.
2. **Frontend account and CRUD screens.** Registration/login/logout, list, create/edit forms,
   status/due date, and deletion confirmation. Keep HTTP/state organized. Fetch antiforgery
   tokens for writes and after identity changes. Handle loading, empty/error states,
   expired sessions, and field errors.
3. **Frontend verification.** Real API flows with two users, keyboard access, small screens,
   and browser console checks. Remove unused template assets.
4. **Final setup/presentation.** React/API hosting, clean install, story/architecture/TDD/
   tradeoffs/CRUD/isolation demo, and final GenAI presentation record.

Deferred nits: centralize repeated project settings (N3), remove unused frontend assets (N4),
consider timestamps and creation-order ties (N6), and resolve the relative database path (N10).
All deliverables and presentation materials must remain in English.

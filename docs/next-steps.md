# Next steps

## Backend checkpoint: ready for independent review

Domain validation fixes, explicit commit boundaries, task use cases, cookie authentication,
antiforgery, HTTP CRUD, isolated tests, migration, Development seed, and API reference are implemented.
See the backend handoff for coverage and known limitations.

## Next work

1. **Claude backend review.** Review the branch and return findings before frontend CRUD.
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
and consider timestamps and creation-order ties (N6).
All deliverables and presentation materials must remain in English.

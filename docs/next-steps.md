# Next steps

## Review 05 follow-up ready for Review 06

Public session startup removes the anonymous 401 console error. Happy-path browser checks now
require a completely clean console. Wrong-password, validation, session-expiry, and retry scenarios
are named negative tests with narrow expected-status allowances.

The frontend is formatted and split into useTasks, TaskToolbar, and task/account components.
Credential validation is in auth, with shared task statuses reused across validation and controls.
See review-05-fixes-handoff.md for red/green evidence and setup verification.

## Remaining work

1. Claude Review 06: review the M6 fix and separate S12/S13 refactors before merging.
2. Address any final code findings with focused tests.
3. Prepare the presentation: story, architecture, TDD history, demo, and GenAI correction examples.
4. Finalize hosting/deployment choices after review. The current demo deliberately uses the
   README's two-terminal API/Vite setup; optional single-command SPA hosting is deferred.

Previously optional backend nits remain deferred: shared settings, creation timestamps/order,
relative database resolution, malformed-JSON root classification, validation wording, and final
.NET formatting. N15 describes expected deserialization behavior and requires no action.
All project and presentation content must remain in English.

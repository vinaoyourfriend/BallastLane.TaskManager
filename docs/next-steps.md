# Next steps

## Code review closed

Review 08 approved the Review 07 fixes, which were merged into main at `16f9e03`.
The two optional follow-ups (N29, N30) were approved in Review 09 and merged into main:
the SQLite exception filter is clearer, and required-field messages use consistent English wording.

See [the final nits record](reviews/review-08-nits.md) for the changes and verification.
The full suite passed with 103 backend tests, 26 frontend tests and 12 browser scenarios,
plus build, lint and frontend/.NET formatting checks.

Independent frontend review and the fresh-clone setup check are complete.
The presentation deck is ready but has not yet been delivered.

## Remaining work

1. Deliver the prepared presentation: story, architecture, TDD history, demo, and GenAI correction examples.
2. Finalize any hosting/deployment choices. The demo uses the README's two-terminal API/Vite
   setup; optional single-command SPA hosting is deferred.

Optional Review 07 items N23-N27 remain deferred: empty-Guid validation attributes,
metadata-driven OpenAPI authorization, a PUT response-body contract, consolidated email
normalization, and shared validation limits. The UTC seed-date choice (N22) is documented.

Previously optional backend items remain deferred: shared settings, creation timestamps/order,
relative database resolution, and malformed-JSON root classification. Required-field wording
and .NET formatting have now been completed. N15 describes expected deserialization behavior
and requires no action. All project and presentation content must remain in English.

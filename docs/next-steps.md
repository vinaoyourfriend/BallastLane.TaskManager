# Next steps

## S18 fixed and approved

Review 08 approved the Review 07 fixes, which were merged into main at `9e3dce1`.
The two optional follow-ups (N29, N30) were approved in Review 09 and merged into main:
the SQLite exception filter is clearer, and required-field messages use consistent English wording.

See [the final nits record](reviews/review-08-nits.md) for those earlier changes. A final live API
probe after Review 09 found S18: a PUT or DELETE could return 500 when the loaded task was
deleted before saving. S18 was fixed test-first. Claude Code independently reviewed and approved
the fix at `2571622`, and it is merged into main. Review 09 predates this fix.

Latest S18 verification, repeated during the independent review: 111 backend tests (Domain 12, Application 13, Infrastructure 6,
Api 80), 26 frontend tests and 12 browser scenarios passed. Locked restore, npm ci, build, lint,
and frontend/.NET formatting checks passed. These results are from the S18 run, not Review 09.
The [GenAI record](genai.md#s18-task-deleted-between-load-and-save) includes the observed red/green results.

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

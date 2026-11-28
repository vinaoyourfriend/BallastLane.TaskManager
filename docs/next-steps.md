# Next steps

## Review 07 fixes ready for Review 08

S15 and S16 are fixed with separate failing-test and passing-implementation commits.
The S17 readability refactor and N21 .NET formatting are separate commits.
N19, N20, N22 and N28 are also addressed.

See [the Review 08 handoff](reviews/review-07-fixes-handoff.md) for the changes,
commit evidence, verification results and deliberately deferred optional items.
Review 06 approved the prior implementation; Review 07 remained approved and identified
these follow-ups. Independent Review 08 is the next checkpoint.

## Remaining work

1. Claude Review 08: verify the Review 07 fixes on `fix/review-07`.
2. Merge the approved follow-up branch into main after review.
3. Prepare the presentation: story, architecture, TDD history, demo, and GenAI correction examples.
4. Finalize hosting/deployment choices. The demo uses the README's two-terminal API/Vite setup;
   optional single-command SPA hosting is deferred.

Optional Review 07 items N23-N27 remain deferred: empty-Guid validation attributes,
metadata-driven OpenAPI authorization, a PUT response-body contract, consolidated email
normalization, and shared validation limits. The UTC seed-date choice (N22) is documented.

Previously optional backend items remain deferred: shared settings, creation timestamps/order,
relative database resolution, malformed-JSON root classification, and validation wording.
.NET formatting has now been completed. N15 describes expected deserialization behavior
and requires no action. All project and presentation content must remain in English.

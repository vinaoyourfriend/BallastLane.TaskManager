# Review 08 nits: N29 and N30

- **Author:** Codex
- **Date:** 2026-11-28
- **Branch:** `fix/review-08-nits`
- **Baseline:** merged `main` at `9e3dce1`
- **Source:** [Review 08](review-08.md)

## Changes

- **N29:** extracted `IsUniqueViolation` in `AccountService`. The exception filter now reads
  clearly and survives `dotnet format`. The SQLite error codes and matching behavior are unchanged.
- **N30:** explicit required-field messages for title, status, due date, email and password.
  API field keys, status codes, validation rules and problem-response format remain unchanged.

Five API regression cases failed with the original DataAnnotations wording in `d36a3e7`,
then passed after `c6ee797`. The N29 pure refactor is `9e9555c`.

## Verification

- Backend Release suite: **103 passed**.
- Frontend suite: **26 passed**.
- Desktop/mobile browser suite: **12 passed**.
- Frontend production build, lint and `format:check`: passed.
- `dotnet format --no-restore --verify-no-changes`: passed.
- Browser-test backend build: zero warnings and errors.
- Browser runner stopped its servers and removed its temporary database.

Review 08 already approved the earlier changes, which were merged before this branch.
This completion record adds developer verification for the two optional nits.

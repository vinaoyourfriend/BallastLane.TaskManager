# Next steps

Each slice starts with a failing behavior test, continues with the minimum passing implementation,
and ends with review/refactoring.

1. **Registration/login and database.** Register Identity/authentication, implement AuthController,
   add migrations and an idempotent Development seed. Acceptance: persistence after restart,
   password hashing through UserManager, duplicate handling, invalid password rejection,
   /me returns 401 without a session, and logout invalidates the session.
   Define and test cookies, CSRF protection, and HTTPS.
2. **Authenticated HTTP CRUD.** Implement remaining use cases and TasksController, obtaining the
   owner from claims. POST returns 201/Location, GET 200, PUT/DELETE 204, invalid input 400,
   missing resources 404, and anonymous requests 401. User B cannot read/update/delete user A's
   tasks. Test nulls, limits, invalid enum values, missing/invalid/past dates, invalid IDs,
   and cancellation.
3. **Complete frontend.** Registration/login/logout, listing, creation/editing, and deletion with
   confirmation. Cover loading, error, empty state, expired session, labels, keyboard use,
   and small screens. Test flows against the real API and check the browser console.
4. **Demonstration.** Working Development data/credentials, clean setup, same-origin React/API
   hosting, and final README.
5. **Presentation.** User story, architecture, tradeoffs, TDD, CRUD demo, and cross-user access
   prevention. Complete the GenAI record with prompt, code, corrections/rejected suggestions,
   and test evidence.

Document credentials when they work. The project repository is hosted on GitHub.
All deliverables, including presentation materials and demo content, must be in English.

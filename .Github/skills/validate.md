# Validate (R-PIV) Skill

After implementing an approved slice:

1. Compare the changes with the approved plan and issue acceptance criteria. Check service boundaries, DTO mapping, dependency injection, and separation of business logic from persistence.
2. Run `dotnet build` and record the result. Resolve failures introduced by the change before continuing.
3. Add or update relevant xUnit tests for changed behavior, including applicable validation failures, missing resources, and unavailable REST dependencies. Run `dotnet test` and report passing, failing, and skipped tests accurately.
4. When persistence changes, run relevant database integration checks if the required environment is available. Report checks that could not run; passing in-memory tests does not verify PostgreSQL behavior.
5. Review the final diff for unintended changes and confirm the acceptance criteria with the available evidence.
6. Prepare a pull request with a summary and validation results. Follow `.github/skills/review.md` for the review pass and record findings as `Fixed` or `Deferred`, including reasons for deferrals.

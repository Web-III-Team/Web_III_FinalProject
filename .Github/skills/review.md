# Pull Request Review Skill

When asked to review a pull request:
1. Read the diff using the GitHub MCP server.
2. Verify the changes against the linked GitHub issue.
3. Check for architectural violations (e.g., cross-service DB queries, missing DI registrations, missing test coverage).
4. List findings and wait for the human to mark them as `Fixed` or `Deferred`.
5. Output the final review record as a comment on the PR.